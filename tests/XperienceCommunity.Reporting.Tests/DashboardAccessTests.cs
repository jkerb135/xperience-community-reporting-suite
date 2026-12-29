using System.Reflection;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Admin.TestTraffic;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Who can open a dashboard that belongs to a workspace, and what keeps it in its workspace.</summary>
public class DashboardAccessTests
{
    private const int Shared = 1;
    private const int Team = 2;

    /// <summary>Dashboards 1 (shared), 2 (workspace 5), 3 (workspace 6) and 4 (a workspace that is gone), the first two with a tile of the same ID.</summary>
    /// <returns>The harness, with a user who can view no workspace.</returns>
    private static LoaderHarness WithDashboards()
    {
        var harness = new LoaderHarness();
        harness.Tiles.Dashboards.AddRange(
        [
            new(Shared, "Tests.Shared", "Shared", 30),
            new(Team, "Tests.Team", "Team", 30, 5),
            new(3, "Tests.Other", "Other", 30, 6),
            new(4, "Tests.Gone", "Gone", 30, 99),
        ]);
        harness.Tiles.Add(1, dashboardId: Shared);
        harness.Tiles.Add(2, dashboardId: Team);
        return harness;
    }

    /// <summary>Gives the pages whose URL holds a dashboard's ID.</summary>
    /// <returns>The page types.</returns>
    public static TheoryData<Type> DashboardPages() =>
        [.. typeof(DashboardAccess).Assembly.GetCustomAttributes<UIPageAttribute>().Select(page => page.Type)
            .Except([typeof(DashboardsApplication), typeof(DashboardsWorkspacePage), typeof(DashboardListingPage), typeof(DashboardCreatePage), typeof(TestTrafficPage)])];

    /// <summary>Creates a page of a dashboard and validates it, as Kentico does before showing it and before each command. Services the tests don't have are null.</summary>
    /// <param name="services">The services.</param>
    /// <param name="type">The page's type.</param>
    /// <param name="id">The ID for every parameter of the URL.</param>
    /// <returns>The page's answer.</returns>
    internal static Task<PageValidationResult> Validate(IServiceProvider services, Type type, int id)
    {
        var constructor = type.GetConstructors().Single();
        object page = constructor.Invoke([.. constructor.GetParameters().Select(parameter => services.GetService(parameter.ParameterType))]);
        foreach (var parameter in type.GetProperties().Where(property => property.GetCustomAttribute<PageParameterAttribute>() is not null))
        {
            parameter.SetValue(page, id);
        }

        return (Task<PageValidationResult>)type.GetMethod(nameof(DashboardPage.ValidatePage))!.Invoke(page, null)!;
    }

    /// <summary>Runs a call of the assistant functions.</summary>
    /// <typeparam name="T">The type of the answer.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="call">The call.</param>
    /// <returns>The answer.</returns>
    private static async Task<T> Assistant<T>(LoaderHarness harness, Func<ReportingAssistantFunctions, Task<T>> call)
    {
        using var scope = harness.Services.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>());
    }

    // Bugs: existing dashboards disappear after an upgrade, the filter is missing or inverted, or a deleted workspace opens its dashboards to everyone.
    [Theory]
    [InlineData(null, 0, "Shared")]
    [InlineData(typeof(ContentHubApplication), 5, "Shared, Team")]
    [InlineData(typeof(FormsApplication), 6, "Shared, Other")]
    public async Task A_user_sees_shared_dashboards_and_those_of_the_workspaces_they_can_view(Type? application, int workspaceId, string expected)
    {
        using var harness = WithDashboards();
        if (application is not null)
        {
            harness.Permissions.Viewable.Add((application, workspaceId));
        }

        using var scope = harness.Services.CreateScope();
        var visible = await scope.ServiceProvider.GetRequiredService<DashboardAccess>().List(CancellationToken.None);

        Assert.Equal(expected, string.Join(", ", visible.Select(item => item.Dashboard.DisplayName)));
    }

    // Bug: only the listing hides a dashboard, and its pages and their commands, which Kentico validates the same way, still answer to its ID.
    [Theory]
    [MemberData(nameof(DashboardPages))]
    public async Task Every_page_of_a_hidden_dashboard_answers_as_if_it_were_missing(Type type)
    {
        using var harness = WithDashboards();
        using var scope = harness.Services.CreateScope();

        var hidden = await Validate(scope.ServiceProvider, type, Team);

        Assert.False(hidden.IsValid);
        Assert.Equal((await Validate(scope.ServiceProvider, type, 1000)).ErrorMessageKey, hidden.ErrorMessageKey);
        Assert.True((await Validate(scope.ServiceProvider, type, Shared)).IsValid);
        harness.Permissions.Viewable.Add((typeof(ContentHubApplication), 5));
        Assert.True((await Validate(scope.ServiceProvider, type, Team)).IsValid);
    }

    // Bug: the server trusts the workspace in the URL, so a user puts a dashboard into a workspace that isn't theirs.
    [Theory]
    [InlineData(6)]
    [InlineData(99)]
    public async Task Creating_in_a_workspace_the_user_cannot_view_is_refused(int workspaceId)
    {
        using var harness = WithDashboards();
        harness.Permissions.Viewable.Add((typeof(ContentHubApplication), 5));
        using var scope = harness.Services.CreateScope();

        var response = await new CreatePage(scope.ServiceProvider.GetRequiredService<DashboardAccess>(), scope.ServiceProvider.GetRequiredService<AccessFields>()) { WorkspaceId = workspaceId }.Save(new DashboardSettingsModel { Name = "New" }, []);

        Assert.Equal(FormSubmissionStatus.ValidationFailure, Assert.IsAssignableFrom<ICommandResponse<FormSubmissionResult>>(response).Result.Status);
    }

    // Bug: someone creates a dashboard for others only, and can't open what they just made; only an administrator can undo it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_choice_that_would_lock_its_author_out_is_refused(bool administrator)
    {
        using var harness = WithDashboards();
        harness.SignedIn.UserId = 2;
        if (administrator)
        {
            harness.Tiles.Administrators.Add(2);
        }

        using var scope = harness.Services.CreateScope();
        var fields = scope.ServiceProvider.GetRequiredService<AccessFields>();
        var page = new CreatePage(scope.ServiceProvider.GetRequiredService<DashboardAccess>(), fields);
        var items = await fields.Build(new SheetAudience(true, [], []), [], CancellationToken.None);
        async Task<bool> IsRefused() => (await page.Save(new DashboardSettingsModel { Name = "New" }, [.. items])) is ICommandResponse<FormSubmissionResult> { Result.Status: FormSubmissionStatus.ValidationFailure };

        // Without what writes, a save that isn't refused throws.
        if (administrator)
        {
            await Assert.ThrowsAnyAsync<Exception>(IsRefused);
        }
        else
        {
            Assert.True(await IsRefused());
        }
    }

    // Bugs: the server trusts the row's ID, so a user pulls a hidden dashboard into their own workspace, or it trusts the drop-down's value.
    [Theory]
    [InlineData(3, "5")]
    [InlineData(Team, "6")]
    [InlineData(Team, "99")]
    [InlineData(Team, "")]
    public async Task Moving_a_hidden_dashboard_or_to_a_workspace_the_user_cannot_view_is_refused(int dashboardId, string workspace)
    {
        using var harness = WithDashboards();
        harness.Permissions.Viewable.Add((typeof(ContentHubApplication), 5));
        using var scope = harness.Services.CreateScope();
        // Without a store, a move that isn't refused fails the test.
        var page = new DashboardListingPage(scope.ServiceProvider.GetRequiredService<DashboardAccess>(), null!, null!, null!, null!);

        var response = await page.Move(dashboardId, new MoveDashboardModel { Workspace = workspace });

        Assert.Equal(CommandResponseMessageLevel.Error, Assert.Single(response.Messages).Level);
    }

    // Bugs: the copy misses a tile's settings, its default range or who can open it, its views point at the original's tiles, or a locked view opens.
    [Fact]
    public async Task A_copy_has_the_tiles_range_audience_and_views_of_the_original_under_a_name_and_code_name_of_its_own()
    {
        using var harness = WithDashboards();
        harness.Permissions.Viewable.Add((typeof(ContentHubApplication), 5));
        var audience = new SheetAudience(true, [7], [42]);
        harness.Tiles.Dashboards[1] = harness.Tiles.Dashboards[1] with { DefaultRangeDays = 90, Audience = audience };
        harness.Tiles.Add(3, dashboardId: Team, properties: """{"Name":"Chosen"}""");
        harness.Tiles.Views[Team] = [new StoredView(1, "Sales", [new TilePlacement(3, 0, 0, 6, 4)], [7], [8])
        {
            Filters = new Dictionary<string, ViewFilterRule> { ["Tests.Channel"] = new(ViewFilterMode.Locked, ["web"]) },
        }];

        var response = await Listing(harness).Clone(Team, new CloneDashboardModel { Workspace = "5" });

        Assert.Equal(CommandResponseMessageLevel.Success, Assert.Single(response.Messages).Level);
        var copy = harness.Tiles.Dashboards[^1];
        Assert.Equal<(string, int, int?)>(("Team (copy)", 90, 5), (copy.DisplayName, copy.DefaultRangeDays, copy.WorkspaceId));
        Assert.NotEqual("Tests.Team", copy.CodeName);
        Assert.True(copy.Audience.IsRestricted);
        Assert.Equal([7, 42], [.. copy.Audience.Roles, .. copy.Audience.Users]);

        var originals = await harness.Tiles.List(Team, CancellationToken.None);
        var copies = await harness.Tiles.List(copy.Id, CancellationToken.None);
        Assert.Equal(originals.Select(Content), copies.Select(Content));
        Assert.Empty(copies.Select(tile => tile.Placement.TileId).Intersect(originals.Select(tile => tile.Placement.TileId)));

        var view = Assert.Single(await harness.Tiles.ListViews(copy.Id, CancellationToken.None));
        Assert.Equal("Sales", view.Name);
        Assert.Equal([7, 8], [.. view.Roles, .. view.Users]);
        Assert.Equal(ViewFilterMode.Locked, view.FindFilter("Tests.Channel")!.Mode);
        var shown = copies.Single(tile => tile.Placement.TileId == Assert.Single(view.Places).TileId);
        Assert.Equal("""{"Name":"Chosen"}""", shown.Properties);
        Assert.Equal((0, 0, 6, 4), (view.Places[0].X, view.Places[0].Y, view.Places[0].Width, view.Places[0].Height));
        Assert.Equal(3, Assert.Single(harness.Tiles.Views[Team]).Places[0].TileId);
    }

    // Bugs: people get a second email from a copy they never subscribed to, or someone's unsaved changes end up in the copy.
    [Fact]
    public async Task A_copy_gets_neither_the_subscriptions_nor_the_unsaved_changes_of_the_original()
    {
        using var harness = WithDashboards();
        var saved = await harness.Tiles.List(Shared, CancellationToken.None);
        harness.Subscriptions.Items.Add(new Subscription(1, Shared, 42, new ReportSchedule(ReportFrequency.Daily, DayOfWeek.Sunday, 8), new Dictionary<string, IReadOnlyList<string>>(), new DateTime(2026, 1, 1)));
        var drafts = harness.Services.GetRequiredService<IDraftStore>();
        await drafts.Save(Shared, 42, new StoredDraft(saved, [.. saved, saved[0] with { Title = "Unsaved", Placement = new TilePlacement(-1, 4, 0, 4, 3) }], new DateTime(2026, 6, 1)), CancellationToken.None);

        await Listing(harness).Clone(Shared, new CloneDashboardModel { Workspace = WorkspaceOptions.Shared });

        int copyId = harness.Tiles.Dashboards[^1].Id;
        Assert.Equal(saved.Select(Content), (await harness.Tiles.List(copyId, CancellationToken.None)).Select(Content));
        Assert.DoesNotContain(harness.Subscriptions.Items, subscription => subscription.DashboardId == copyId);
        Assert.Null(await drafts.Find(copyId, 42, CancellationToken.None));
    }

    // Bugs: the server trusts the row's ID, so a user copies a dashboard with tiles hidden from them into one they own, or trusts the drop-down's value.
    [Theory]
    [InlineData(3, "5")]
    [InlineData(4, "5")]
    [InlineData(Team, "6")]
    [InlineData(Team, "99")]
    [InlineData(Team, "")]
    public async Task Cloning_a_hidden_dashboard_or_into_a_workspace_the_user_cannot_view_is_refused(int dashboardId, string workspace)
    {
        using var harness = WithDashboards();
        harness.Permissions.Viewable.Add((typeof(ContentHubApplication), 5));

        var response = await Listing(harness).Clone(dashboardId, new CloneDashboardModel { Workspace = workspace });

        Assert.Equal(CommandResponseMessageLevel.Error, Assert.Single(response.Messages).Level);
        Assert.Equal(4, harness.Tiles.Dashboards.Count);
    }

    // Bug: a copy offers other filters than its original, or starts to react to chart items.
    [Fact]
    public async Task A_copy_has_the_filters_of_its_original()
    {
        using var harness = WithDashboards();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = ["Tests.Region"], FiltersByAnyItem = false };

        await Listing(harness).Clone(Shared, new CloneDashboardModel { Workspace = WorkspaceOptions.Shared });

        Assert.Equal(["Tests.Region"], harness.Tiles.Dashboards[^1].Filters);
        Assert.False(harness.Tiles.Dashboards[^1].FiltersByAnyItem);
    }

    // Bug: " (copy)" makes the name of a dashboard with the longest name too long for its column, and the copy fails.
    [Fact]
    public async Task The_name_of_a_copy_is_cut_to_the_longest_a_dashboard_can_have()
    {
        using var harness = WithDashboards();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { DisplayName = new string('a', DashboardInfo.DisplayNameMaxLength) };

        await Listing(harness).Clone(Shared, new CloneDashboardModel { Workspace = WorkspaceOptions.Shared });

        Assert.Equal(DashboardInfo.DisplayNameMaxLength, harness.Tiles.Dashboards[^1].DisplayName.Length);
    }

    /// <summary>Gives the dashboards listing of the signed-in user. Its other services are null, so only <see cref="DashboardAccess"/> may be used.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The listing page.</returns>
    private static DashboardListingPage Listing(LoaderHarness harness) =>
        new(harness.Services.CreateScope().ServiceProvider.GetRequiredService<DashboardAccess>(), null!, null!, null!, null!);

    /// <summary>Gives what a copy of a tile must keep: everything but its ID and when it was saved.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The tile's content.</returns>
    private static object Content(StoredTile tile) =>
        (tile.Kind, tile.ComponentIdentifier, tile.View, tile.Properties, tile.Title, tile.Description, tile.Placement.X, tile.Placement.Y, tile.Placement.Width, tile.Placement.Height);

    // Bug: an assistant's edit that doesn't mention the workspace opens a private dashboard to everyone, also when the workspace is gone.
    [Theory]
    [InlineData("Tests.Team", null, 5)]
    [InlineData("Tests.Gone", null, 99)]
    [InlineData("Tests.Team", "tests.other", 6)]
    [InlineData("Tests.Team", "", null)]
    public async Task Replacing_keeps_the_workspace_unless_another_is_asked_for(string codeName, string? workspace, int? expected)
    {
        using var harness = WithDashboards();

        var result = await Assistant(harness, functions => functions.Save(new AssistantDashboard(codeName, "Renamed", 30, workspace, []), true, CancellationToken.None));

        Assert.Equal("replaced", result.Status);
        Assert.Equal(expected, harness.Tiles.Dashboards.Single(dashboard => dashboard.DisplayName == "Renamed").WorkspaceId);
    }

    // Bug: a misspelled workspace creates a dashboard that everyone sees.
    [Fact]
    public async Task An_unknown_workspace_is_refused_naming_the_valid_ones()
    {
        using var harness = new LoaderHarness();

        var result = await Assistant(harness, functions => functions.Save(new AssistantDashboard("Tests.New", "New", 30, "Tests.Taem", []), false, CancellationToken.None));

        Assert.Contains("Tests.Team", Assert.Single(result.Problems!), StringComparison.Ordinal);
        Assert.Empty(harness.Tiles.Dashboards);
    }

    // Bug: the code of a dashboard whose workspace is gone shares it with everyone on the next site without saying so.
    [Fact]
    public async Task Code_of_a_dashboard_whose_workspace_is_gone_reports_a_problem()
    {
        using var harness = WithDashboards();

        Assert.NotNull((await Assistant(harness, functions => functions.GetCode("Tests.Gone", CancellationToken.None)))!.Problems);
    }

    // Bug: a new dashboard shows its totals to everyone because its creator didn't, or may not, choose who can see it.
    [Theory]
    [InlineData(false, 42)]
    [InlineData(true, null)]
    public async Task A_new_dashboard_is_its_creators_alone_until_someone_chooses(bool isAdministrator, int? expected)
    {
        using var harness = new LoaderHarness();
        harness.SignedIn.UserId = 42;
        if (isAdministrator)
        {
            harness.Tiles.Administrators.Add(42);
        }

        using var scope = harness.Services.CreateScope();
        var page = new CreatePage(scope.ServiceProvider.GetRequiredService<DashboardAccess>(), null!);

        var audience = await page.Audience(new Dictionary<int, SheetAudience>());

        Assert.True(audience!.IsRestricted);
        Assert.Empty(audience.Roles);
        Assert.Equal(expected is { } user ? [user] : [], audience.Users);
        Assert.Same(SheetAudience.Everyone, await page.Audience(new Dictionary<int, SheetAudience> { [AccessFields.Whole] = SheetAudience.Everyone }));
    }

    // Bugs: a dashboard an assistant makes, or the one a new installation starts with, is open to everyone; or replacing one changes who can see it.
    [Fact]
    public async Task Dashboards_nobody_made_in_the_admin_start_with_administrators_only()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        Task<AssistantSaveResult> Save(bool replace) =>
            Assistant(harness, functions => functions.Save(new AssistantDashboard("Tests.New", "New", 30, null, []), replace, CancellationToken.None));

        await scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(FirstDashboard.Define(customerDataPlatform: false), CancellationToken.None);
        await Save(replace: false);

        Assert.Equal(2, harness.Tiles.Dashboards.Count);
        Assert.All(harness.Tiles.Dashboards, dashboard => Assert.True(dashboard.Audience is { IsRestricted: true, Roles.Count: 0, Users.Count: 0 }));

        harness.Tiles.Dashboards[1] = harness.Tiles.Dashboards[1] with { Audience = SheetAudience.Everyone };
        Assert.Equal("replaced", (await Save(replace: true)).Status);
        Assert.False(harness.Tiles.Dashboards[1].Audience.IsRestricted);
    }

    // Bug: the code of a dashboard only some people can see opens it to everyone on the next site.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Code_of_a_restricted_dashboard_keeps_it_restricted(bool isRestricted)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Few", "Few", 30) { Audience = new SheetAudience(isRestricted, [7], []) });

        var result = await Assistant(harness, functions => functions.GetCode("Tests.Few", CancellationToken.None));

        Assert.Equal(isRestricted, result!.Code.Contains("IsRestricted = true", StringComparison.Ordinal));
        Assert.Equal(isRestricted, result.Problems is not null);
    }

    /// <summary>The form for a new dashboard without what writes, so a save that isn't refused fails the test.</summary>
    /// <param name="access">Tells which workspaces the user can view.</param>
    /// <param name="fields">Reads who can see the new dashboard.</param>
    private sealed class CreatePage(DashboardAccess access, AccessFields fields) : DashboardSettingsPageBase(null!, null!, null!, access, null!, null!, fields, null!)
    {
        /// <inheritdoc />
        protected override int? DashboardId => null;

        /// <summary>Gives who could see the new dashboard.</summary>
        /// <param name="chosen">What the form's fields say.</param>
        /// <returns>The audience.</returns>
        public Task<SheetAudience?> Audience(IReadOnlyDictionary<int, SheetAudience> chosen) => FindAudience(chosen);

        /// <summary>Saves a form that passed Kentico's own rules.</summary>
        /// <param name="model">The submitted values.</param>
        /// <param name="items">The form's items.</param>
        /// <returns>The response.</returns>
        public Task<ICommandResponse> Save(DashboardSettingsModel model, ICollection<IFormItem> items) => ProcessFormData(model, items);
    }
}
