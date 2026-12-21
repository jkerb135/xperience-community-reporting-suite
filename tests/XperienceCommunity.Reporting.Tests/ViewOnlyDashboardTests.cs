using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Dashboards that only the people of their views can open: who gets in, what being in a view opens, and who may give that.</summary>
public class ViewOnlyDashboardTests
{
    private const int Administrator = 1;
    private const int Editor = 2;
    private const int Seller = 3;
    private const int Outsider = 4;
    private const int SalesRole = 7;

    /// <summary>
    /// Dashboard 1, only for the people of its views and in workspace 6: tiles 10 and 20 show marketing data of workspace 5, and tile 30
    /// needs a developer's permission. View 1 is for the sales role and the editor and has tiles 10 and 30; view 2 is for nobody and has
    /// tile 20. Dashboard 2 is for everyone and has tile 40, the same data as tile 10.
    /// </summary>
    /// <returns>The harness, with the seller signed in.</returns>
    private static LoaderHarness WithViewOnly()
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Probe.Workspaces = properties => [new(typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), properties.Count)];
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30, 6, ViewsOnly: true));
        harness.Tiles.Dashboards.Add(new(2, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(10, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Add(20, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Add(30, properties: """{"count":5}""");
        harness.Tiles.Add(40, dashboardId: 2, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Views[1] =
        [
            new(1, "Sales", [new(10, 0, 0, 4, 3), new(30, 4, 0, 4, 3)], [SalesRole], [Editor]),
            new(2, "Empty", [new(20, 0, 0, 4, 3)], [], []),
        ];
        harness.Tiles.Roles[Seller] = [SalesRole];
        harness.Tiles.Administrators.Add(Administrator);
        SignIn(harness, Seller, SystemPermissions.UPDATE, ReportingPermissions.MarketingData, ReportingPermissions.ManageAccess, ReportingPermissions.Export, "Tests.Secret");
        return harness;
    }

    /// <summary>Signs a user in.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="userId">The user.</param>
    /// <param name="without">The permissions the user doesn't have.</param>
    private static void SignIn(LoaderHarness harness, int userId, params string[] without)
    {
        harness.SignedIn.UserId = userId;
        harness.Permissions.Denied.Clear();
        harness.Permissions.Denied.UnionWith(without);
    }

    /// <summary>Gives the signed-in user the workspace the marketing tiles read.</summary>
    /// <param name="harness">The harness.</param>
    private static void AllowWorkspace(LoaderHarness harness) =>
        harness.Permissions.Viewable.Add((typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), 5));

    /// <summary>Runs a command of a dashboard's page as the signed-in user, in a scope of its own.</summary>
    /// <typeparam name="T">What the command gives.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="command">The command.</param>
    /// <param name="dashboardId">The dashboard.</param>
    /// <returns>Its answer.</returns>
    private static async Task<T> OnPage<T>(LoaderHarness harness, Func<DashboardPage, Task<T>> command, int dashboardId = 1)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = dashboardId;
        return await command(page);
    }

    /// <summary>Tells whether the signed-in user can open dashboard 1.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>True when the page is valid.</returns>
    private static async Task<bool> CanOpen(LoaderHarness harness) => (await OnPage(harness, page => page.ValidatePage())).IsValid;

    /// <summary>Loads a tile as the signed-in user.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="tileId">The tile.</param>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="draft">Whether unsaved changes count.</param>
    /// <returns>The state's name.</returns>
    private static async Task<string> Load(LoaderHarness harness, int tileId, int dashboardId = 1, bool draft = false) =>
        (await OnPage(harness, page => page.LoadTile(new LoadTileArguments { TileId = tileId, From = "2026-06-01", To = "2026-06-15", Draft = draft }, CancellationToken.None), dashboardId)).Result.State;

    /// <summary>Changes a view in the signed-in user's draft, which has to work.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="view">What to change.</param>
    private static async Task SaveView(LoaderHarness harness, SaveViewArguments view) =>
        Assert.Null((await OnPage(harness, page => page.SaveView(view, CancellationToken.None))).Result.Message);

    /// <summary>Changes the settings of a tile in the signed-in user's draft, as the properties panel does.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="tileId">The tile.</param>
    /// <param name="properties">The new settings.</param>
    private static async Task SaveProperties(LoaderHarness harness, int tileId, string properties)
    {
        using var scope = harness.Services.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<DashboardCommands>().SaveProperties(1, true, tileId, _ => Task.FromResult(true), "Changed", null, null, properties, CancellationToken.None));
    }

    /// <summary>Saves the signed-in user's changes for everyone.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The answer.</returns>
    private static async Task<SaveDraftResult> Save(LoaderHarness harness) =>
        (await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = true }, CancellationToken.None))).Result;

    // Bugs: being in a view opens the page but its tiles stay closed; or it opens more than the view, a developer's tile, or the same data on another dashboard.
    [Fact]
    public async Task People_of_a_view_see_its_tiles_without_data_permissions_and_nothing_else()
    {
        using var harness = WithViewOnly();

        Assert.True(await CanOpen(harness));
        var read = (await OnPage(harness, page => page.ListTiles(new DraftArguments(), CancellationToken.None))).Result;
        Assert.Equal([10], read.Tiles.Select(tile => tile.Id));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 10));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 20));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 30));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 40, dashboardId: 2));
        var export = await OnPage(harness, page => page.ExportTile(new LoadTileArguments { TileId = 10, From = "2026-06-01", To = "2026-06-15" }, CancellationToken.None));
        Assert.Null(export.Result.Content);
    }

    // Bug: the tile's settings are checked as the viewer's form shows them, where a form they may not view is no choice, so the tile fails.
    [Fact]
    public async Task A_tile_loads_when_its_settings_name_something_the_viewer_may_not_choose()
    {
        using var harness = WithViewOnly();
        harness.Tiles.Add(50, properties: """{"form":"5"}""", widget: "Tests.FormMarketing");
        harness.Tiles.Views[1] = [harness.Tiles.Views[1][0] with { Places = [new TilePlacement(50, 0, 0, 4, 3)] }];

        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 50));
    }

    // Bugs: the choice adds people but keeps nobody out, or a view without people, as on a site it was deployed to, opens to everyone.
    [Fact]
    public async Task Someone_in_no_view_cannot_open_it_whatever_they_may_see_and_an_administrator_can()
    {
        using var harness = WithViewOnly();
        SignIn(harness, Outsider);
        AllowWorkspace(harness);
        harness.Permissions.Viewable.Add((typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), 6));
        Assert.False(await CanOpen(harness));

        SignIn(harness, Outsider, SystemPermissions.UPDATE);
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 10));

        // The seller's only role was deleted.
        harness.Tiles.Roles.Clear();
        SignIn(harness, Seller, SystemPermissions.UPDATE);
        Assert.False(await CanOpen(harness));

        SignIn(harness, Administrator);
        Assert.True(await CanOpen(harness));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 20));
    }

    // Bug: an editor in a view points its tile at another workspace's data and reads it before saving.
    [Fact]
    public async Task An_unsaved_change_does_not_open_other_data_to_an_editor_in_a_view()
    {
        using var harness = WithViewOnly();
        SignIn(harness, Editor, ReportingPermissions.MarketingData);
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 10, draft: true));

        await SaveProperties(harness, 10, """{"count":6}""");

        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 10, draft: true));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 10));
    }

    // Bug: the page hides the choice, but a direct call, or an old draft saved over a newer choice, still opens the dashboard.
    [Fact]
    public async Task Without_Manage_access_nobody_can_change_who_can_open_it()
    {
        using var harness = WithViewOnly();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { ViewsOnly = false, WorkspaceId = null };
        SignIn(harness, Editor, ReportingPermissions.ManageAccess);
        AllowWorkspace(harness);

        Assert.False((await OnPage(harness, page => page.SetViewsOnly(new ViewsOnlyArguments { ViewsOnly = true }, CancellationToken.None))).Result.Saved);
        await SaveView(harness, new SaveViewArguments { ViewId = 1, Name = "Renamed" });
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { ViewsOnly = true };

        Assert.False((await Save(harness)).Saved);
        Assert.True(harness.Tiles.Dashboards[0].ViewsOnly);
    }

    // Bug: someone gives others data they may not see themselves, by any of the ways a save opens a tile to somebody.
    [Theory]
    [InlineData("choice")]
    [InlineData("tile")]
    [InlineData("settings")]
    [InlineData("people")]
    public async Task Nobody_can_share_a_tile_they_cannot_see_themselves(string way)
    {
        using var harness = WithViewOnly();
        SignIn(harness, Editor);
        if (way == "choice")
        {
            harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { ViewsOnly = false };
        }

        await (way switch
        {
            "choice" => OnPage(harness, page => page.SetViewsOnly(new ViewsOnlyArguments { ViewsOnly = true }, CancellationToken.None)),
            "tile" => SaveView(harness, new SaveViewArguments { ViewId = 1, TileIds = [10, 20, 30] }),
            "settings" => SaveProperties(harness, 10, """{"count":5,"name":"other"}"""),
            _ => SaveView(harness, new SaveViewArguments { ViewId = 1, RoleIds = [SalesRole, 8] }),
        });

        Assert.False((await Save(harness)).Saved);
        AllowWorkspace(harness);
        Assert.True((await Save(harness)).Saved);
    }

    // Bug: the check blocks an editor from arranging a view that has a tile they can't see, or from taking one out.
    [Fact]
    public async Task What_is_shared_already_does_not_stop_other_changes()
    {
        using var harness = WithViewOnly();
        SignIn(harness, Editor, ReportingPermissions.MarketingData, ReportingPermissions.ManageAccess, "Tests.Secret");
        await SaveView(harness, new SaveViewArguments { ViewId = 1, Name = "Renamed", TileIds = [10] });

        Assert.True((await Save(harness)).Saved);
        Assert.Equal("Renamed", harness.Tiles.Views[1][0].Name);
    }

    // Bug: an editor saves themselves out of the dashboard, and only an administrator can undo it.
    [Fact]
    public async Task A_save_that_would_lock_its_author_out_is_refused()
    {
        using var harness = WithViewOnly();
        AllowWorkspace(harness);
        SignIn(harness, Editor);
        await SaveView(harness, new SaveViewArguments { ViewId = 1, UserIds = [] });
        Assert.False((await Save(harness)).Saved);

        SignIn(harness, Administrator);
        await SaveView(harness, new SaveViewArguments { ViewId = 1, UserIds = [] });
        Assert.True((await Save(harness)).Saved);
    }

    // Bugs: emails follow the old rule, so chosen people get none and others still do; or the editors' warning counts people who see everything meant for them.
    [Fact]
    public async Task Emails_and_the_editors_warning_follow_the_same_rule()
    {
        using var harness = WithViewOnly();
        harness.Tiles.Views[1] = [harness.Tiles.Views[1][0] with { Places = [new TilePlacement(10, 0, 0, 4, 3)] }];
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW], email: "seller@example.com");
        harness.Audience.Add(Outsider, "Outsider", [SystemPermissions.VIEW, ReportingPermissions.MarketingData], workspaces: [5, 6], email: "outsider@example.com");
        foreach (var id in new[] { Seller, Outsider })
        {
            harness.Subscriptions.Items.Add(new(id, 1, id, new(ReportFrequency.Daily, DayOfWeek.Monday, 8), new Dictionary<string, string?>(),
                LoaderHarness.Today.AddDays(-2).ToDateTime(TimeOnly.MinValue), null));
        }

        await harness.SendDue();

        Assert.Equal("seller@example.com", Assert.Single(harness.Emails.Queue).Recipients);
        SignIn(harness, Administrator);
        Assert.Equal(0, (await OnPage(harness, page => page.ListMissingAccess(new DraftArguments(), CancellationToken.None))).Result.UserCount);
    }
}
