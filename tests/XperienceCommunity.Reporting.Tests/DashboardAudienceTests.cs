using CMS.Membership;

using Kentico.Xperience.Admin.Base.Forms;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Who can see a dashboard and its views, what that opens to them, and who may give it.</summary>
public class DashboardAudienceTests
{
    private const int Administrator = 1;
    private const int Editor = 2;
    private const int Seller = 3;
    private const int Outsider = 4;
    private const int SalesRole = 7;

    /// <summary>What someone with only View doesn't have.</summary>
    private static readonly string[] dataAccess =
        [SystemPermissions.UPDATE, ReportingPermissions.MarketingData, ReportingPermissions.ManageAccess, ReportingPermissions.Export, "Tests.Secret"];

    /// <summary>
    /// Dashboard 1, the whole of it only for the editor: tiles 10 and 20 show marketing data of workspace 5, and tile 30 needs a developer's
    /// permission. View 1 is for the sales role and has tiles 10 and 30; view 2 is for nobody and has tile 20. Dashboard 2 is for everyone
    /// and has tiles 40, marketing data of workspace 5, and 50, which needs a developer's permission.
    /// </summary>
    /// <returns>The harness, with nobody able to view a workspace.</returns>
    private static LoaderHarness WithAudiences()
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Probe.Workspaces = properties => [new(typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), properties.Count)];
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Audience = new SheetAudience(true, [], [Editor]) });
        harness.Tiles.Dashboards.Add(new(2, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(10, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Add(20, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Add(30, properties: """{"count":5}""");
        harness.Tiles.Add(40, dashboardId: 2, properties: """{"count":5}""", widget: "Tests.Marketing");
        harness.Tiles.Add(50, dashboardId: 2, properties: """{"count":5}""");
        harness.Tiles.Views[1] =
        [
            new(1, "Sales", [new(10, 0, 0, 4, 3), new(30, 4, 0, 4, 3)], [SalesRole], []),
            new(2, "Empty", [new(20, 0, 0, 4, 3)], [], []),
        ];
        harness.Tiles.Roles[Seller] = [SalesRole];
        harness.Tiles.Administrators.Add(Administrator);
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

    /// <summary>Tells whether the signed-in user can open a dashboard.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="dashboardId">The dashboard.</param>
    /// <returns>True when the page is valid.</returns>
    private static async Task<bool> CanOpen(LoaderHarness harness, int dashboardId = 1) => (await OnPage(harness, page => page.ValidatePage(), dashboardId)).IsValid;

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
        Assert.Null(await scope.ServiceProvider.GetRequiredService<DashboardCommands>().SaveProperties(1, true, tileId, LoaderHarness.AllowedAll(), "Changed", null, null, properties, CancellationToken.None));
    }

    /// <summary>Saves the signed-in user's changes for everyone.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The answer.</returns>
    private static async Task<SaveDraftResult> Save(LoaderHarness harness) =>
        (await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = true }, CancellationToken.None))).Result;

    /// <summary>Lists the tiles the signed-in user gets.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="viewId">The view asked for; null for what the user starts on.</param>
    /// <returns>The IDs of the tiles.</returns>
    private static async Task<IEnumerable<int>> Tiles(LoaderHarness harness, int dashboardId = 1, int? viewId = null) =>
        (await OnPage(harness, page => page.ListTiles(new DraftArguments { ViewId = viewId }, CancellationToken.None), dashboardId)).Result.Tiles.Select(tile => tile.Id);

    // Bug: a dashboard for everyone still hides its data from the roles that can open it.
    [Fact]
    public async Task Someone_with_only_View_sees_an_unrestricted_dashboard_and_its_data()
    {
        using var harness = WithAudiences();
        SignIn(harness, Outsider, dataAccess);

        Assert.True(await CanOpen(harness, 2));
        Assert.Equal([40], await Tiles(harness, 2));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 40, dashboardId: 2));
    }

    // Bug: the tile's settings are checked as the viewer's form shows them, where a form they may not view is no choice, so the tile fails.
    [Fact]
    public async Task A_tile_loads_when_its_settings_name_something_the_viewer_may_not_choose()
    {
        using var harness = WithAudiences();
        harness.Tiles.Add(60, properties: """{"form":"5"}""", widget: "Tests.FormMarketing");
        SignIn(harness, Seller, dataAccess);
        harness.Tiles.Views[1] = [harness.Tiles.Views[1][0] with { Places = [new TilePlacement(60, 0, 0, 4, 3)] }];

        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 60));
    }

    // Bug: the list offers Edit, Move, Clone and Delete to someone who sees only a view, and each answers that the dashboard no longer exists.
    [Theory]
    [InlineData(Seller, false)]
    [InlineData(Administrator, true)]
    public async Task The_list_knows_who_sees_the_whole_dashboard(int userId, bool isWhole)
    {
        using var harness = WithAudiences();
        SignIn(harness, userId, dataAccess);
        using var scope = harness.Services.CreateScope();

        var listed = await scope.ServiceProvider.GetRequiredService<DashboardAccess>().List(CancellationToken.None);

        Assert.Equal(isWhole, listed.Single(item => item.Dashboard.Id == 1).IsWhole);
    }

    // Bugs: the restriction hides the dashboard but a direct call still answers; or access to every kind of data counts as being chosen.
    [Fact]
    public async Task A_restricted_dashboard_and_view_open_only_to_their_people_and_administrators()
    {
        using var harness = WithAudiences();
        SignIn(harness, Outsider);
        AllowWorkspace(harness);
        Assert.False(await CanOpen(harness));
        Assert.Empty(await Tiles(harness, viewId: 1));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 10));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 10, draft: true));

        SignIn(harness, Seller, dataAccess);
        Assert.True(await CanOpen(harness));

        SignIn(harness, Editor);
        Assert.Equal([10, 20, 30], await Tiles(harness));

        SignIn(harness, Administrator);
        Assert.Equal([10, 20, 30], await Tiles(harness));
    }

    // Bug: a request without a signed-in user counts as the developer's local assistant, which has no user either and sees everything.
    [Fact]
    public async Task Without_a_signed_in_user_a_restricted_dashboard_stays_closed()
    {
        using var harness = WithAudiences();
        SignIn(harness, 0);
        AllowWorkspace(harness);

        Assert.False(await CanOpen(harness));
        Assert.Empty(await Tiles(harness));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 10));
    }

    // Bugs: a view's people reach the rest of the dashboard by asking for it; or the permission to edit does, although they were left out.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Someone_with_only_a_view_gets_nothing_that_is_only_on_the_whole_dashboard(bool mayEdit)
    {
        using var harness = WithAudiences();
        SignIn(harness, Seller, mayEdit ? [] : dataAccess);
        int[] theirs = mayEdit ? [10, 30] : [10];

        Assert.Equal(theirs, await Tiles(harness));
        Assert.Equal(theirs, await Tiles(harness, viewId: 0));
        Assert.Equal(theirs, await Tiles(harness, viewId: 2));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 10));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 20));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, 20, draft: true));

        var opened = await OnPage(harness, page => page.ConfigureTemplateProperties(new DashboardClientProperties()));
        Assert.False(opened.CanUpdate);
        Assert.Null(opened.Whole);
        Assert.Null(Assert.Single(opened.Views).TileIds);
        Assert.False((await Save(harness)).Saved);
        using var scope = harness.Services.CreateScope();
        Assert.False((await DashboardAccessTests.Validate(scope.ServiceProvider, typeof(DashboardEditPage), 1)).IsValid);
    }

    // Bug: a dashboard deployed to another site arrives without its people and opens to everyone there.
    [Fact]
    public async Task What_is_restricted_to_nobody_is_for_administrators_only()
    {
        using var harness = WithAudiences();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Audience = new SheetAudience(true, [], []) };
        harness.Tiles.Roles.Clear();
        foreach (int user in new[] { Editor, Seller, Outsider })
        {
            SignIn(harness, user);
            Assert.False(await CanOpen(harness));
        }

        SignIn(harness, Administrator);
        Assert.True(await CanOpen(harness));
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 20));
    }

    // Bug: the page hides the choice, but a direct call or a new view still gives access.
    [Fact]
    public async Task Without_Manage_access_nobody_can_change_who_can_see_it()
    {
        using var harness = WithAudiences();
        SignIn(harness, Editor, ReportingPermissions.ManageAccess);
        AllowWorkspace(harness);

        Assert.NotNull((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 1, IsRestricted = false }, CancellationToken.None))).Result.Message);
        Assert.NotNull((await OnPage(harness, page => page.SaveView(new SaveViewArguments { Name = "Open", TileIds = [20], IsRestricted = false }, CancellationToken.None))).Result.Message);

        // A view they add is closed until someone who may opens it.
        await SaveView(harness, new SaveViewArguments { Name = "New", TileIds = [20] });
        Assert.True((await Save(harness)).Saved);
        SignIn(harness, Outsider, dataAccess);
        Assert.False(await CanOpen(harness));
    }

    // Bugs: unsaved changes begun before the settings were changed put the old people back when they are saved, or are reported as a conflict.
    [Fact]
    public async Task Saving_older_changes_keeps_who_was_chosen_in_the_settings_since()
    {
        using var harness = WithAudiences();
        SignIn(harness, Editor, ReportingPermissions.ManageAccess);
        await SaveView(harness, new SaveViewArguments { ViewId = 1, Name = "Renamed" });

        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Audience = new SheetAudience(true, [], [Editor, Outsider]) };
        await harness.Tiles.SaveViewAudiences(1, new Dictionary<int, SheetAudience> { [1] = new(true, [], [Outsider]) }, CancellationToken.None);

        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Result.Saved);
        Assert.Equal([Editor, Outsider], harness.Tiles.Dashboards[0].Audience.Users);
        Assert.Equal("Renamed", harness.Tiles.Views[1][0].Name);
        Assert.Equal([Outsider], harness.Tiles.Views[1][0].Users);
        Assert.Empty(harness.Tiles.Views[1][0].Roles);
    }

    // Bugs: a choice for a saved view is accepted and then lost; or that for a new view is lost, or keeps people who don't exist.
    [Fact]
    public async Task Unsaved_changes_choose_people_only_for_a_new_view()
    {
        using var harness = WithAudiences();
        harness.Audience.Add(Outsider, "Outsider", [SystemPermissions.VIEW]);
        SignIn(harness, Editor);
        AllowWorkspace(harness);

        Assert.NotNull((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 2, IsRestricted = false }, CancellationToken.None))).Result.Message);
        await SaveView(harness, new SaveViewArguments { Name = "New", TileIds = [20], IsRestricted = true, UserIds = [Outsider, 999] });
        Assert.True((await Save(harness)).Saved);

        Assert.Equal([Outsider], harness.Tiles.Views[1][2].Users);
        SignIn(harness, Outsider, dataAccess);
        Assert.Equal([20], await Tiles(harness));
    }

    // Bugs: the fields of one view overwrite those of another, start without the people chosen before, carry a default limit of Kentico's
    // that refuses every save or a second person, or a submitted ID that doesn't exist is stored.
    [Fact]
    public async Task The_settings_form_has_the_people_of_the_dashboard_and_of_each_view()
    {
        using var harness = WithAudiences();
        harness.Audience.Add(Editor, "Editor", [SystemPermissions.VIEW]);
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW]);
        using var scope = harness.Services.CreateScope();
        var form = scope.ServiceProvider.GetRequiredService<AccessFields>();
        var items = await form.Build(new SheetAudience(true, [], [Editor]), harness.Tiles.Views[1], CancellationToken.None);

        Assert.All(items.OfType<IFormComponent>(), field => Assert.DoesNotContain(field.ValidationRules, rule => rule is MaxLengthValidationRule or MaxItemsValidationRule { Properties.MaxItems: not 0 }));
        var unchanged = await form.Read(items, [1, 2], CancellationToken.None);
        Assert.Equal([Editor], unchanged[AccessFields.Whole].Users);
        Assert.Equal([SalesRole], unchanged[1].Roles);
        Assert.True(unchanged[2].IsRestricted);
        Assert.False(unchanged[2].HasPeople);

        IFormComponent Field(int id, string part) => items.OfType<IFormComponent>().Single(field => field.Name == AccessFields.NameOf(id, part));
        Field(1, "Choice").SetObjectValue("everyone");
        Field(2, "Users").SetObjectValue(new[] { Seller, 999 });
        var changed = await form.Read(items, [1, 2], CancellationToken.None);
        Assert.Equal([Editor], changed[AccessFields.Whole].Users);
        Assert.False(changed[1].IsRestricted);
        Assert.Empty(changed[1].Roles);
        Assert.Equal([Seller], changed[2].Users);

        // A view deleted while the form was open.
        Assert.Equal([AccessFields.Whole, 1], (await form.Read(items, [1], CancellationToken.None)).Keys.Order());
    }

    // Bug: an editor publishes data they may not see, or reads it from their own unsaved change.
    [Theory]
    [InlineData("add")]
    [InlineData("settings")]
    [InlineData("view")]
    public async Task Nobody_can_publish_data_they_cannot_see_themselves(string way)
    {
        using var harness = WithAudiences();
        SignIn(harness, Editor);
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, 10, draft: true));

        // The saved tile stays open; only what changes needs the editor's own access.
        int tileId = 10;
        if (way == "add")
        {
            tileId = (await OnPage(harness, page => page.AddTile(new AddTileArguments { Identifier = "Tests.Marketing" }, CancellationToken.None))).Result.Tile!.Id;
        }
        else if (way == "settings")
        {
            await SaveProperties(harness, 10, """{"count":5,"name":"other"}""");
        }
        else
        {
            await SaveView(harness, new SaveViewArguments { ViewId = 1, TileIds = [10, 20, 30] });
        }

        if (way != "view")
        {
            Assert.Equal(nameof(TileState.NotFound), await Load(harness, tileId, draft: true));
        }

        Assert.False((await Save(harness)).Saved);
        AllowWorkspace(harness);
        harness.Permissions.Viewable.Add((typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), new ProbeProperties().Count));
        Assert.True((await Save(harness)).Saved);
    }

    // Bug: the check blocks an editor from arranging a dashboard that has a tile whose data they can't see on their own.
    [Fact]
    public async Task What_is_published_already_does_not_stop_other_changes()
    {
        using var harness = WithAudiences();
        SignIn(harness, Editor, ReportingPermissions.MarketingData, ReportingPermissions.ManageAccess, "Tests.Secret");
        await SaveView(harness, new SaveViewArguments { ViewId = 1, Name = "Renamed", TileIds = [10] });

        Assert.True((await Save(harness)).Saved);
        Assert.Equal("Renamed", harness.Tiles.Views[1][0].Name);
    }

    // Bug: being chosen, or the dashboard being for everyone, counts as the permission a developer asked for, or as the one to export.
    [Theory]
    [InlineData(1, Seller, 10, 30)]
    [InlineData(2, Outsider, 40, 50)]
    public async Task A_developers_permission_and_Export_are_still_needed(int dashboardId, int user, int open, int secret)
    {
        using var harness = WithAudiences();
        SignIn(harness, user, dataAccess);
        async Task<string?> Export() => (await OnPage(harness,
            page => page.ExportTile(new ExportTileArguments { TileId = open, From = "2026-06-01", To = "2026-06-15" }, CancellationToken.None), dashboardId)).Result.Content;

        Assert.Equal([open], await Tiles(harness, dashboardId));
        Assert.Equal(nameof(TileState.NotFound), await Load(harness, secret, dashboardId));
        Assert.Null(await Export());

        SignIn(harness, user, [.. dataAccess.Except(["Tests.Secret", ReportingPermissions.Export])]);
        Assert.Equal(nameof(TileState.Loaded), await Load(harness, secret, dashboardId));
        Assert.NotNull(await Export());
    }

    // Bug: emails follow another rule, so chosen people get none, others still do, or a view's people get the whole dashboard.
    [Fact]
    public async Task Emails_follow_the_same_rule()
    {
        using var harness = WithAudiences();
        await harness.Tiles.SaveProperties(10, "On the view", null, null, """{"count":5}""");
        await harness.Tiles.SaveProperties(20, "Only on the whole", null, null, """{"count":5}""");
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW], email: "seller@example.com");
        harness.Audience.Add(Outsider, "Outsider", [SystemPermissions.VIEW, ReportingPermissions.MarketingData], workspaces: [5], email: "outsider@example.com");
        foreach (int id in new[] { Seller, Outsider })
        {
            harness.Subscriptions.Items.Add(new(id, 1, id, new(ReportFrequency.Daily, DayOfWeek.Monday, 8), new Dictionary<string, IReadOnlyList<string>>(),
                LoaderHarness.Today.AddDays(-2).ToDateTime(TimeOnly.MinValue), null));
        }

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.Equal("seller@example.com", email.Recipients);
        Assert.Contains("On the view", email.PlainTextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Only on the whole", email.PlainTextBody, StringComparison.Ordinal);
    }
}
