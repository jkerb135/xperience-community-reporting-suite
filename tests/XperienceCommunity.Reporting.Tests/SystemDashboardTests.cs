using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The system dashboard the tests register: one tile, and a workspace of its own.</summary>
public sealed class ProbeSystemDashboard : SystemDashboard
{
    /// <inheritdoc />
    public override DashboardDefinition Define() =>
        new("Tests.System", "Original", [new("Tests.Probe", "Original tile", 0, 0, 4, 3)]) { DefaultRangeDays = 90, Workspace = "Tests.Other" };
}

/// <summary>A system dashboard whose tile names a widget nobody registered.</summary>
public sealed class BrokenSystemDashboard : SystemDashboard
{
    /// <inheritdoc />
    public override DashboardDefinition Define() => new("Tests.BrokenSystem", "Broken", [new("Tests.Gone", "Gone", 0, 0, 4, 3)]);
}

/// <summary>Dashboards that come with the site's code: created when missing, not deleted, and reset to the original.</summary>
public class SystemDashboardTests
{
    // Bugs: only the button protects a system dashboard; or one whose package was uninstalled, or that the site turned off, can never be deleted.
    [Theory]
    [InlineData("Tests.System", true, true)]
    [InlineData("tests.system", true, true)]
    [InlineData("XperienceReporting.MarketingOverview", true, true)]
    [InlineData("XperienceReporting.MarketingOverview", false, false)]
    [InlineData("Tests.Uninstalled", true, false)]
    public async Task Only_a_dashboard_of_the_running_code_refuses_to_be_deleted(string codeName, bool createFirstDashboard, bool isRefused)
    {
        using var harness = new LoaderHarness(options => options.CreateFirstDashboard = createFirstDashboard);
        harness.Tiles.Dashboards.Add(new(1, codeName, "Dashboard", 30));

        Assert.Equal(isRefused, await RefusesDelete(harness, 1));
    }

    // Bug: copies of a system dashboard pile up, because they can't be deleted either.
    [Fact]
    public async Task The_clone_of_a_system_dashboard_can_be_deleted()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new(1, "Tests.System", "Original", 30));

        await Listing(harness).Clone(1, new CloneDashboardModel { Workspace = WorkspaceOptions.Shared });

        Assert.False(await RefusesDelete(harness, harness.Tiles.Dashboards[^1].Id));
    }

    // Bugs: a system dashboard never appears; a restart wipes people's changes; one package's mistake keeps every dashboard away.
    [Fact]
    public async Task A_start_creates_what_is_missing_leaves_what_exists_and_skips_what_is_broken()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new(1, "XperienceReporting.MarketingOverview", "Edited", 7));

        await CreateMissing(harness);
        await CreateMissing(harness);

        Assert.Equal(["Edited", "Original"], harness.Tiles.Dashboards.Select(dashboard => dashboard.DisplayName));
        Assert.Equal("Original tile", Assert.Single(await harness.Tiles.List(2, CancellationToken.None)).Title);
        Assert.Empty(await harness.Tiles.List(1, CancellationToken.None));
    }

    // Bug: a site that turned the library's dashboard off gets it at the next start.
    [Fact]
    public async Task A_start_does_not_create_the_first_dashboard_when_it_is_turned_off()
    {
        using var harness = new LoaderHarness(options => options.CreateFirstDashboard = false);

        await CreateMissing(harness);

        Assert.DoesNotContain(harness.Tiles.Dashboards, dashboard => dashboard.CodeName == FirstDashboard.CodeName);
    }

    // Bugs: a reset leaves people's tiles, or opens the dashboard to more people: those of the workspace it was defined with, or everyone.
    [Fact]
    public async Task A_reset_restores_the_name_range_and_tiles_and_keeps_the_workspace_and_audience()
    {
        using var harness = new LoaderHarness();
        var audience = new SheetAudience(true, [], [42]);
        harness.Tiles.Dashboards.Add(new(1, "Tests.System", "Renamed", 7, 5) { Audience = audience });
        harness.Tiles.Add(8);
        harness.Tiles.Add(9);

        var response = await Listing(harness).Reset(1);

        Assert.Equal(CommandResponseMessageLevel.Success, Assert.Single(response.Messages).Level);
        var dashboard = Assert.Single(harness.Tiles.Dashboards);
        Assert.Equal<(int, string, int, int?)>((1, "Original", 90, 5), (dashboard.Id, dashboard.DisplayName, dashboard.DefaultRangeDays, dashboard.WorkspaceId));
        Assert.Same(audience, dashboard.Audience);
        Assert.Equal("Original tile", Assert.Single(await harness.Tiles.List(1, CancellationToken.None)).Title);
    }

    // Bugs: a request made by hand resets a dashboard the user can't see, or empties an ordinary one or one whose definition is broken.
    [Theory]
    [InlineData("Tests.System", 7)]
    [InlineData("Tests.Ordinary", 42)]
    [InlineData("Tests.BrokenSystem", 42)]
    public async Task A_reset_that_cannot_be_done_is_refused_and_changes_nothing(string codeName, int allowedUser)
    {
        using var harness = new LoaderHarness();
        var before = new StoredDashboard(1, codeName, "Mine", 30) { Audience = new SheetAudience(true, [], [allowedUser]) };
        harness.Tiles.Dashboards.Add(before);
        harness.Tiles.Add(8);

        var response = await Listing(harness).Reset(1);

        Assert.Equal(CommandResponseMessageLevel.Error, Assert.Single(response.Messages).Level);
        Assert.Equal(before, Assert.Single(harness.Tiles.Dashboards));
        Assert.Equal(8, Assert.Single(await harness.Tiles.List(1, CancellationToken.None)).Placement.TileId);
    }

    /// <summary>Asks the list to delete a dashboard, as a request made by hand would.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <returns>True when the page refuses; false when it goes on to Kentico's own delete.</returns>
    private static async Task<bool> RefusesDelete(LoaderHarness harness, int dashboardId)
    {
        ICommandResponse<RowActionResult>? response = null;

        // Without a database, a delete that isn't refused throws.
        var exception = await Record.ExceptionAsync(async () => response = await Listing(harness).Delete(dashboardId));
        return exception is null && Assert.Single(response!.Messages).Level == CommandResponseMessageLevel.Error;
    }

    /// <summary>Does what the library does when the site starts, after its installation.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>A task that completes with the last dashboard.</returns>
    private static async Task CreateMissing(LoaderHarness harness)
    {
        using var scope = harness.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SystemDashboards>().CreateMissing(CancellationToken.None);
    }

    /// <summary>Gives the dashboards listing of the signed-in user, without what reaches the database.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The listing page.</returns>
    private static DashboardListingPage Listing(LoaderHarness harness)
    {
        var services = harness.Services.CreateScope().ServiceProvider;
        return new(services.GetRequiredService<DashboardAccess>(), null!, null!, null!, services.GetRequiredService<SystemDashboards>());
    }
}
