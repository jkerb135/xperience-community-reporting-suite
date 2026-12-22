using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Views: which tiles their people get and where, on the page, by ID and by email, and what editing does to them.</summary>
public class ViewTests
{
    private const int Editor = 1;
    private const int Seller = 2;
    private const int SalesRole = 7;

    /// <summary>
    /// Dashboard 1 with open tiles 10, 20 and 30 one below the other, and tile 40 that needs a permission. View 1 is for the sales role and has
    /// tiles 30 and 10, in that order; view 2 is for the seller by name and has tile 20; view 3 is for somebody else and has tile 40.
    /// Only the editor can see the whole dashboard.
    /// </summary>
    /// <returns>The harness, with the seller signed in, who may do everything but edit.</returns>
    private static async Task<LoaderHarness> WithViews()
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30) { Audience = new SheetAudience(true, [], [Editor]) });
        foreach (int id in new[] { 10, 20, 30 })
        {
            harness.Tiles.Add(id, widget: "Tests.Open");
            await harness.Tiles.SaveProperties(id, $"Tile {id}", null, null, null);
        }

        harness.Tiles.Add(40);
        harness.Tiles.Views[1] =
        [
            new(1, "Sales", [new(30, 0, 0, 8, 3), new(10, 8, 0, 4, 3)], [SalesRole], []),
            new(2, "Personal", [new(20, 0, 0, 12, 4)], [], [Seller]),
            new(3, "Board", [new(40, 0, 0, 4, 3)], [], [99]),
        ];
        harness.Tiles.Roles[Seller] = [SalesRole];
        SignIn(harness, Seller);
        return harness;
    }

    /// <summary>Signs a user in; only the editor may edit.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="userId">The user.</param>
    private static void SignIn(LoaderHarness harness, int userId)
    {
        harness.SignedIn.UserId = userId;
        harness.Permissions.Denied.Clear();
        if (userId != Editor)
        {
            harness.Permissions.Denied.Add(SystemPermissions.UPDATE);
        }
    }

    /// <summary>Runs a command of the dashboard page as the signed-in user, in a scope of its own.</summary>
    /// <typeparam name="T">What the command gives.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="command">The command.</param>
    /// <returns>Its answer.</returns>
    private static async Task<T> OnPage<T>(LoaderHarness harness, Func<DashboardPage, Task<T>> command)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return await command(page);
    }

    /// <summary>Reads a view, or the whole dashboard, as the signed-in user.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="viewId">The view asked for.</param>
    /// <param name="draft">Whether unsaved changes count.</param>
    /// <returns>What the page gets.</returns>
    private static async Task<TileListResult> Read(LoaderHarness harness, int? viewId = null, bool draft = false) =>
        (await OnPage(harness, page => page.ListTiles(new DraftArguments { ViewId = viewId, Draft = draft }, CancellationToken.None))).Result;

    /// <summary>Adds or changes a view as the signed-in user.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="view">What to change.</param>
    /// <returns>The answer.</returns>
    private static async Task<SaveViewResult> SaveView(LoaderHarness harness, SaveViewArguments view) =>
        (await OnPage(harness, page => page.SaveView(view, CancellationToken.None))).Result;

    /// <summary>Saves the signed-in user's changes for everyone.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="replaceOthers">Whether to replace what somebody else saved.</param>
    /// <returns>The answer.</returns>
    private static async Task<SaveDraftResult> SaveDraft(LoaderHarness harness, bool replaceOthers = false) =>
        (await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = replaceOthers }, CancellationToken.None))).Result;

    // Bug: the view only hides tiles in the browser, so their titles, data or files are still given out by ID.
    [Fact]
    public async Task Someone_in_a_view_gets_its_tiles_in_its_places_and_no_other_tile()
    {
        using var harness = await WithViews();
        harness.Tiles.Views[1] = [harness.Tiles.Views[1][0]];

        var opened = await OnPage(harness, page => page.ConfigureTemplateProperties(new DashboardClientProperties()));

        Assert.Equal([(30, 0, 0, 8), (10, 8, 0, 4)], opened.Tiles.Select(tile => (tile.Id, tile.X, tile.Y, tile.Width)));
        static LoadTileArguments Tile(int id) => new() { TileId = id, From = "2026-06-01", To = "2026-06-15", Draft = true };
        Assert.Equal(nameof(TileState.Loaded), (await OnPage(harness, page => page.LoadTile(Tile(30), CancellationToken.None))).Result.State);
        Assert.NotNull((await OnPage(harness, page => page.ExportTile(Tile(30), CancellationToken.None))).Result.Content);
        var outside = (await OnPage(harness, page => page.LoadTile(Tile(20), CancellationToken.None))).Result;
        Assert.Equal((await OnPage(harness, page => page.LoadTile(Tile(1000), CancellationToken.None))).Result, outside);
        Assert.Null((await OnPage(harness, page => page.ExportTile(Tile(20), CancellationToken.None))).Result.Content);
    }

    // Bug: the wrong view opens, a second one can't be reached, or a direct call opens someone else's.
    [Fact]
    public async Task Someone_in_two_views_starts_on_the_first_and_can_choose_only_their_own()
    {
        using var harness = await WithViews();

        var start = await Read(harness);
        Assert.Equal(1, start.ViewId);
        Assert.Equal(["Sales", "Personal"], start.Views.Select(view => view.Name));
        Assert.All(start.Views, view => Assert.True(view.TileIds is null && view.RoleIds is null && view.UserIds is null));

        Assert.Equal([20], (await Read(harness, 2)).Tiles.Select(tile => tile.Id));
        var foreign = await Read(harness, 3);
        Assert.Equal((1, 2), (foreign.ViewId, foreign.Tiles.Count));
    }

    // Bugs: having a view still takes the whole dashboard away from its people, or they don't start on their view.
    [Fact]
    public async Task Someone_with_a_view_of_an_unrestricted_dashboard_starts_on_it_and_can_choose_the_whole()
    {
        using var harness = await WithViews();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Audience = SheetAudience.Everyone };
        harness.Tiles.Views[1] = [new(4, "For everyone", [new(10, 0, 0, 12, 3)], [], [], IsRestricted: false), .. harness.Tiles.Views[1]];

        var start = await Read(harness);
        var whole = await Read(harness, 0);

        Assert.Equal((1, true), (start.ViewId, start.Whole is not null));
        Assert.Equal(["For everyone", "Sales", "Personal"], start.Views.Select(view => view.Name));
        Assert.Equal((0, 4), (whole.ViewId, whole.Tiles.Count));
    }

    // Bug: adding the first view locks out, or narrows the dashboard for, everyone it doesn't name.
    [Fact]
    public async Task Someone_in_no_view_gets_the_whole_dashboard()
    {
        using var harness = await WithViews();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Audience = SheetAudience.Everyone };
        SignIn(harness, 50);

        var read = await Read(harness, 3);

        Assert.Equal(0, read.ViewId);
        Assert.Empty(read.Views);
        Assert.Equal([10, 20, 30, 40], read.Tiles.Select(tile => tile.Id));
    }

    // Bug: being put in a view counts as the permission the developer asked for.
    [Fact]
    public async Task A_permission_hides_its_tile_in_a_view_too()
    {
        using var harness = await WithViews();
        SignIn(harness, 99);
        Assert.Equal([40], (await Read(harness)).Tiles.Select(tile => tile.Id));

        harness.Permissions.Denied.Add("Tests.Secret");

        Assert.Empty((await Read(harness)).Tiles);
        var load = new LoadTileArguments { TileId = 40, From = "2026-06-01", To = "2026-06-15" };
        Assert.Equal(nameof(TileState.NotFound), (await OnPage(harness, page => page.LoadTile(load, CancellationToken.None))).Result.State);
    }

    // Bug: a new tile shows up for people nobody chose it for, or a removed one stays behind in a view.
    [Fact]
    public async Task An_added_tile_is_in_no_view_until_chosen_and_a_removed_one_leaves_every_view()
    {
        using var harness = await WithViews();
        SignIn(harness, Editor);
        await OnPage(harness, page => page.AddTile(new AddTileArguments { Identifier = "Tests.Open" }, CancellationToken.None));
        await OnPage(harness, page => page.RemoveTile(new RemoveTileArguments { TileId = 30 }, CancellationToken.None));
        Assert.True((await SaveDraft(harness)).Saved);
        int added = (await harness.Tiles.List(1, CancellationToken.None)).Max(tile => tile.Placement.TileId);

        SignIn(harness, Seller);
        Assert.Equal([10], (await Read(harness)).Tiles.Select(tile => tile.Id));

        SignIn(harness, Editor);
        Assert.Null((await SaveView(harness, new SaveViewArguments { ViewId = 1, TileIds = [10, added] })).Message);
        Assert.True((await SaveDraft(harness)).Saved);
        SignIn(harness, Seller);
        // The free space beside tile 10 is used before the rows below it.
        Assert.Equal([(added, 0), (10, 0)], (await Read(harness)).Tiles.Select(tile => (tile.Id, tile.Y)));
    }

    // Bug: a new view keeps the holes of the tiles it leaves out, or two tiles share a place.
    [Theory]
    [InlineData("4,3 4,3 4,3")]
    [InlineData("4,3")]
    [InlineData("8,5 6,2 6,2 5,1 4,4")]
    [InlineData("5,2 5,3 12,1 1,1 1,1 1,1")]
    public void A_new_view_has_no_gaps_and_no_overlaps(string sizes)
    {
        TilePlacement[] tiles = [.. sizes.Split(' ').Select((size, index) => new TilePlacement(index, 0, index * 9, int.Parse(size.Split(',')[0]), int.Parse(size.Split(',')[1])))];

        var packed = TileLayoutRules.Pack(tiles);

        // Every cell down to the last row is covered once.
        var cells = packed.SelectMany(tile => Enumerable.Range(tile.Y, tile.Height).SelectMany(y => Enumerable.Range(tile.X, tile.Width).Select(x => (x, y)))).ToList();
        Assert.Equal(cells.Count, cells.Distinct().Count());
        Assert.Equal(TileLayoutRules.Columns * packed.Max(tile => tile.Y + tile.Height), cells.Count);
        Assert.All(tiles.Zip(packed), pair => Assert.True(pair.Second.TileId == pair.First.TileId && pair.Second.Width >= pair.First.Width && pair.Second.Height >= pair.First.Height));
    }

    // Bug: the email still has the whole dashboard, or the dashboard's order.
    [Fact]
    public async Task The_email_of_someone_in_a_view_has_its_tiles_in_its_order()
    {
        using var harness = await WithViews();
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW], email: "seller@example.com");
        harness.Subscriptions.Items.Add(new(1, 1, Seller, new(ReportFrequency.Daily, DayOfWeek.Monday, 8), new Dictionary<string, IReadOnlyList<string>>(),
            LoaderHarness.Today.AddDays(-2).ToDateTime(TimeOnly.MinValue), null));

        await harness.SendDue();

        string body = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.InRange(body.IndexOf("Tile 30", StringComparison.Ordinal), 0, body.IndexOf("Tile 10", StringComparison.Ordinal));
        Assert.DoesNotContain("Tile 20", body, StringComparison.Ordinal);
    }

    // Bug: when views can't be read, someone who has one is taken for someone who has none and gets everything.
    [Fact]
    public async Task Nothing_is_shown_when_the_views_cannot_be_read()
    {
        using var harness = await WithViews();
        harness.Tiles.ViewsBroken = true;

        await Assert.ThrowsAnyAsync<Exception>(() => Read(harness));
        await Assert.ThrowsAnyAsync<Exception>(() => harness.Load(tileId: 20, canUpdate: false));
    }

    // Bug: the page hides the choice of people, but a direct call, a deletion or an old draft still changes it.
    [Fact]
    public async Task Without_Manage_access_nobody_can_change_who_a_view_is_for()
    {
        using var harness = await WithViews();
        SignIn(harness, Editor);
        harness.Permissions.Denied.Add(ReportingPermissions.ManageAccess);
        var before = harness.Tiles.Views[1];

        Assert.NotNull((await SaveView(harness, new SaveViewArguments { ViewId = 1, UserIds = [Editor] })).Message);
        Assert.NotNull((await SaveView(harness, new SaveViewArguments { Name = "Mine", TileIds = [10], RoleIds = [SalesRole] })).Message);
        Assert.False((await OnPage(harness, page => page.RemoveView(new ViewArguments { ViewId = 1 }, CancellationToken.None))).Result.Saved);
        Assert.Null((await SaveView(harness, new SaveViewArguments { ViewId = 1, Name = "Renamed" })).Message);

        // Someone who may choose people takes the seller out of a view while the draft is open.
        harness.Tiles.Views[1] = [before[0], before[1] with { Users = [] }, before[2]];

        Assert.False((await SaveDraft(harness, replaceOthers: true)).Saved);
        Assert.Empty(harness.Tiles.Views[1][1].Users);
    }
}
