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
using XperienceCommunity.Reporting.Assistant;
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
            .Except([typeof(DashboardsApplication), typeof(DashboardsWorkspacePage), typeof(DashboardListingPage), typeof(DashboardCreatePage)])];

    /// <summary>Creates a page of a dashboard and validates it, as Kentico does before showing it and before each command. Services the tests don't have are null.</summary>
    /// <param name="services">The services.</param>
    /// <param name="type">The page's type.</param>
    /// <param name="id">The ID for every parameter of the URL.</param>
    /// <returns>The page's answer.</returns>
    internal static Task<PageValidationResult> Validate(IServiceProvider services, Type type, int id)
    {
        var constructor = type.GetConstructors().Single();
        var page = constructor.Invoke([.. constructor.GetParameters().Select(parameter => services.GetService(parameter.ParameterType))]);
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

        var response = await new CreatePage(scope.ServiceProvider.GetRequiredService<DashboardAccess>()) { WorkspaceId = workspaceId }.Save(new DashboardSettingsModel { Name = "New" });

        Assert.Equal(FormSubmissionStatus.ValidationFailure, Assert.IsAssignableFrom<ICommandResponse<FormSubmissionResult>>(response).Result.Status);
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
        var page = new DashboardListingPage(scope.ServiceProvider.GetRequiredService<DashboardAccess>(), null!, null!, null!);

        var response = await page.Move(dashboardId, new MoveDashboardModel { Workspace = workspace });

        Assert.Equal(CommandResponseMessageLevel.Error, Assert.Single(response.Messages).Level);
    }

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

    /// <summary>The form for a new dashboard without what writes, so a save that isn't refused fails the test.</summary>
    /// <param name="access">Tells which workspaces the user can view.</param>
    private sealed class CreatePage(DashboardAccess access) : DashboardSettingsPageBase(null!, null!, null!, access, null!)
    {
        /// <inheritdoc />
        protected override int? DashboardId => null;

        /// <summary>Saves a form that passed Kentico's own rules.</summary>
        /// <param name="model">The submitted values.</param>
        /// <returns>The response.</returns>
        public Task<ICommandResponse> Save(DashboardSettingsModel model) => ProcessFormData(model, []);
    }
}
