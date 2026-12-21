using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Changes made in edit mode: who sees them before they are saved, and what saving and canceling do to the dashboard.</summary>
public class DashboardDraftTests
{
    private const int Editor = 1;
    private const int Colleague = 2;

    /// <summary>Dashboard 1 with tiles 10, 20 and 30, one below the other, and the editor signed in.</summary>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithDashboard()
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(10);
        harness.Tiles.Add(20);
        harness.Tiles.Add(30);
        harness.SignedIn.UserId = Editor;
        return harness;
    }

    /// <summary>Runs commands of the dashboard page as the signed-in user, in a scope of their own.</summary>
    /// <typeparam name="T">What the commands give.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="commands">The commands.</param>
    /// <returns>Their answer.</returns>
    private static async Task<T> OnPage<T>(LoaderHarness harness, Func<DashboardPage, Task<T>> commands)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return await commands(page);
    }

    /// <summary>Makes one change of each kind: moves tile 10, renames tile 20, removes tile 30 and adds a tile.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The ID the new tile has until it is saved.</returns>
    private static async Task<int> ChangeEverything(LoaderHarness harness)
    {
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        var (tiles, _) = await scope.ServiceProvider.GetRequiredService<DashboardDrafts>().Read(1, CancellationToken.None);
        Assert.Null(await commands.SaveLayout(1, true, [.. tiles.Select(tile => tile.Placement)],
            [.. tiles.Select(tile => tile.Placement.TileId == 10 ? tile.Placement with { X = 6 } : tile.Placement)], CancellationToken.None));
        Assert.Null(await commands.SaveProperties(1, true, 20, _ => Task.FromResult(true), "Renamed", null, null, null, CancellationToken.None));
        Assert.Null(await commands.RemoveTile(1, true, 30, CancellationToken.None));
        var (added, problem) = await commands.AddTile(1, true, "Tests.Probe", null, _ => Task.FromResult(true), CancellationToken.None);
        Assert.Null(problem);
        return added!.Placement.TileId;
    }

    /// <summary>Reads the saved tiles.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The tiles by ID.</returns>
    private static async Task<IReadOnlyList<StoredTile>> Saved(LoaderHarness harness) =>
        [.. (await harness.Tiles.List(1, CancellationToken.None)).OrderBy(tile => tile.Placement.TileId)];

    // Bug: something was saved on the way, or the dropped changes come back with the next edit.
    [Fact]
    public async Task Canceling_leaves_the_dashboard_exactly_as_it_was()
    {
        using var harness = WithDashboard();
        var before = await Saved(harness);
        await ChangeEverything(harness);

        await OnPage(harness, page => page.DiscardDraft(CancellationToken.None));

        Assert.Equal(before, await Saved(harness));
        var next = (await OnPage(harness, page => page.ListTiles(new DraftArguments { Draft = true }, CancellationToken.None))).Result;
        Assert.Null(next.DraftSince);
        Assert.Equal([10, 20, 30], next.Tiles.Select(tile => tile.Id));
    }

    // Bug: unsaved changes reach other people, on the page or by email.
    [Fact]
    public async Task Everyone_else_keeps_seeing_the_saved_dashboard()
    {
        using var harness = WithDashboard();
        harness.Audience.Add(Colleague, "Reader", [SystemPermissions.VIEW, "Tests.Secret"], email: "reader@example.com");
        harness.Subscriptions.Items.Add(new(1, 1, Colleague, new(EmailReports.ReportFrequency.Daily, DayOfWeek.Monday, 8), new Dictionary<string, string?>(),
            LoaderHarness.Today.AddDays(-2).ToDateTime(TimeOnly.MinValue), null));
        await ChangeEverything(harness);
        harness.SignedIn.UserId = Colleague;

        var opened = await OnPage(harness, page => page.ConfigureTemplateProperties(new DashboardClientProperties()));
        await harness.SendDue();

        Assert.Null(opened.Draft);
        Assert.Equal([(10, 0), (20, 0), (30, 0)], opened.Tiles.Select(tile => (tile.Id, tile.X)));
        Assert.DoesNotContain("Renamed", Assert.Single(harness.Emails.Queue).Body, StringComparison.Ordinal);
    }

    // Bug: only some of the changes are saved, or a kept tile gets a new ID, which breaks what points at it.
    [Fact]
    public async Task Saving_applies_every_change_at_once_and_kept_tiles_keep_their_IDs()
    {
        using var harness = WithDashboard();
        await ChangeEverything(harness);

        var answer = (await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Result;

        Assert.True(answer.Saved);
        var saved = await Saved(harness);
        Assert.Equal(3, saved.Count);
        Assert.Equal((10, 6), (saved[0].Placement.TileId, saved[0].Placement.X));
        Assert.Equal((20, "Renamed"), (saved[1].Placement.TileId, saved[1].Title));
        Assert.True(saved[2].Placement.TileId > 0);
        Assert.Null((await OnPage(harness, page => page.ListTiles(new DraftArguments(), CancellationToken.None))).Result.DraftSince);
    }

    // Bug: saving silently undoes what a colleague saved meanwhile, or the refusal loses the user's own changes.
    [Fact]
    public async Task Saving_over_a_colleagues_changes_is_refused_until_confirmed()
    {
        using var harness = WithDashboard();
        await ChangeEverything(harness);
        await harness.Tiles.SaveProperties(10, "Theirs", null, null, null, CancellationToken.None);
        var theirs = await Saved(harness);

        var refused = (await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Result;

        Assert.Equal((false, true), (refused.Saved, refused.IsConflict));
        Assert.Equal(theirs, await Saved(harness));
        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = true }, CancellationToken.None))).Result.Saved);
        Assert.DoesNotContain(await Saved(harness), tile => tile.Title == "Theirs");
        Assert.Contains(await Saved(harness), tile => tile.Title == "Renamed");
    }

    // Bug: a direct call opens, saves or drops the draft of somebody else, or one's own without the permission to edit.
    [Fact]
    public async Task A_draft_can_be_used_only_by_the_editor_who_made_it()
    {
        using var harness = WithDashboard();
        var added = await ChangeEverything(harness);
        var before = await Saved(harness);
        LoadTileArguments load = new() { TileId = added, From = "2026-06-01", To = "2026-06-15", Draft = true };
        Assert.NotEqual(nameof(TileState.NotFound), (await OnPage(harness, page => page.LoadTile(load, CancellationToken.None))).Result.State);

        harness.SignedIn.UserId = Colleague;
        Assert.Equal(nameof(TileState.NotFound), (await OnPage(harness, page => page.LoadTile(load, CancellationToken.None))).Result.State);
        Assert.Equal([10, 20, 30], (await OnPage(harness, page => page.ListTiles(new DraftArguments { Draft = true }, CancellationToken.None))).Result.Tiles.Select(tile => tile.Id));
        await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = true }, CancellationToken.None));
        await OnPage(harness, page => page.DiscardDraft(CancellationToken.None));
        Assert.Equal(before, await Saved(harness));

        harness.SignedIn.UserId = Editor;
        harness.Permissions.Denied.Add(SystemPermissions.UPDATE);
        Assert.Equal(nameof(TileState.NotFound), (await OnPage(harness, page => page.LoadTile(load, CancellationToken.None))).Result.State);
        Assert.Equal([10, 20, 30], (await OnPage(harness, page => page.ListTiles(new DraftArguments { Draft = true }, CancellationToken.None))).Result.Tiles.Select(tile => tile.Id));
        Assert.False((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Result.Saved);

        harness.Permissions.Denied.Clear();
        Assert.Contains((await OnPage(harness, page => page.ListTiles(new DraftArguments { Draft = true }, CancellationToken.None))).Result.Tiles, tile => tile.Title == "Renamed");
    }
}
