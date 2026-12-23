using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Aira;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What AIRA's dashboard analyst may do for the signed-in user.</summary>
public class DashboardAnalystTests
{
    /// <summary>Asks the analyst for a dashboard with a copy of tile 1, which is on a dashboard only they can see. The new one must be theirs alone too, or they couldn't open it.</summary>
    /// <param name="sameKind">Whether the tile was stored as a widget, as its identifier is registered now; otherwise as a data source.</param>
    /// <param name="permitted">Whether the user has the permission of the widget.</param>
    /// <returns>Whether the dashboard was created.</returns>
    private static async Task<bool> Copy(bool sameKind, bool permitted)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Audience = new SheetAudience(true, [], [42]) });
        harness.Tiles.Add(1, widget: "Tests.Marketing");
        var tile = (await harness.Tiles.Find(1, CancellationToken.None))! with { Kind = sameKind ? ReportComponentKind.Widget : ReportComponentKind.DataSource, Title = "Tile" };
        await harness.Tiles.ReplaceTiles(1, [tile], [], CancellationToken.None);
        if (!permitted)
        {
            harness.Permissions.Denied.Add(ReportingPermissions.MarketingData);
        }

        using var scope = harness.Services.CreateScope();
        var analyst = ActivatorUtilities.CreateInstance<DashboardAnalystFunctions>(scope.ServiceProvider);
        bool created = (await analyst.CreateDashboard("Copy", 30, [new AnalystNewTile { Title = "Tile", CopyOfTileId = 1 }], CancellationToken.None)).Created;
        if (created)
        {
            Assert.Equal((true, 42), (harness.Tiles.Dashboards[^1].Audience.IsRestricted, Assert.Single(harness.Tiles.Dashboards[^1].Audience.Users)));
        }

        return created;
    }

    // Bug: a developer registers an identifier again as the other kind, and a copy of an old tile gives its data to someone without the permission.
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    public async Task A_copied_tile_needs_the_permission_of_its_data(bool sameKind, bool permitted, bool created) =>
        Assert.Equal(created, await Copy(sameKind, permitted));
}
