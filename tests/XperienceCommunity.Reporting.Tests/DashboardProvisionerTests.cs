using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Creating dashboards in code: what is stored loads as defined, existing dashboards stay as they are, and mistakes write nothing.</summary>
public class DashboardProvisionerTests
{
    [Fact]
    public async Task A_created_dashboard_reads_back_with_its_positions_views_and_properties()
    {
        using var harness = new LoaderHarness();
        harness.Source.AnswerWith(["NL", 5], ["DE", 9]);

        var result = await Ensure(harness, new DashboardDefinition("Tests.Sales", "Sales",
        [
            new("Tests.Source", "Contacts by country", 0, 0, 6, 4) { Description = "Everyone who visited.", View = ReportView.Bar("Country", "Count") },
            new("Tests.Probe", "Probe", 6, 1, 5, 3) { Properties = new ProbeProperties { Name = "set in code", Count = 42 } },
        ])
        {
            DefaultRangeDays = 90,
        });

        Assert.True(result.Created);
        Assert.Equal(new StoredDashboard(result.DashboardId, "Tests.Sales", "Sales", 90), Assert.Single(harness.Tiles.Dashboards));

        var tiles = await harness.Tiles.List(result.DashboardId, CancellationToken.None);
        Assert.Equal(["Contacts by country", "Probe"], tiles.Select(tile => tile.Title));
        Assert.Equal(["Everyone who visited.", null], tiles.Select(tile => tile.Description));
        Assert.Equal([new TilePlacement(1, 0, 0, 6, 4), new TilePlacement(2, 6, 1, 5, 3)], tiles.Select(tile => tile.Placement));

        var bars = Assert.IsType<BreakdownResult>((await harness.Load(1, result.DashboardId)).Result);
        Assert.Equal(["DE=9", "NL=5"], bars.Rows.Select(row => $"{row.Label}={row.Value}"));
        Assert.Equal(TileState.Loaded, (await harness.Load(2, result.DashboardId)).State);
        Assert.Equal(("set in code", 42), (harness.Probe.LastProperties!.Name, harness.Probe.LastProperties.Count));
    }

    [Fact]
    public async Task A_dashboard_that_exists_is_left_as_it_is()
    {
        using var harness = new LoaderHarness();
        var first = await Ensure(harness, new DashboardDefinition("Tests.Sales", "Sales", [new("Tests.Probe", "Probe", 0, 0, 4, 3)]));

        var second = await Ensure(harness, new DashboardDefinition("Tests.Sales", "Renamed",
            [new("Tests.Probe", "Moved", 4, 0, 4, 3), new("Tests.Probe", "Added", 0, 3, 4, 3)]));

        Assert.Equal(new DashboardProvisionResult(first.DashboardId, false), second);
        Assert.Equal("Sales", Assert.Single(harness.Tiles.Dashboards).DisplayName);
        Assert.Equal("Probe", Assert.Single(await harness.Tiles.List(first.DashboardId, CancellationToken.None)).Title);
    }

    [Fact]
    public async Task An_unknown_component_is_refused() => await AssertRefused(new TileDefinition("Tests.Gone", "Broken tile", 4, 0, 4, 3));

    // Bug: a description longer than its column fails in SQL halfway through, instead of naming the tile.
    [Fact]
    public async Task A_description_that_is_too_long_is_refused() =>
        await AssertRefused(new TileDefinition("Tests.Probe", "Broken tile", 4, 0, 4, 3) { Description = new string('a', 201) });

    [Theory]
    [InlineData("missing measure")]
    [InlineData("grouped by a measure")]
    [InlineData("line split by the date")]
    [InlineData("too few groups")]
    [InlineData("table grouped by three fields")]
    [InlineData("view on a widget")]
    public async Task A_view_the_component_cannot_show_is_refused(string mistake) => await AssertRefused(
        new TileDefinition(mistake == "view on a widget" ? "Tests.Probe" : "Tests.Source", "Broken tile", 4, 0, 4, 3)
        {
            View = mistake switch
            {
                "missing measure" => ReportView.Number("Removed"),
                "grouped by a measure" => ReportView.Bar("Unique", "Count"),
                "line split by the date" => ReportView.Line("Count", "Day"),
                "too few groups" => ReportView.Donut("Country", "Count", topN: 4),
                "table grouped by three fields" => ReportView.Table(["Day", "Country", "Channel"], ["Count"]),
                "view on a widget" => ReportView.Number("Count"),
                _ => throw new ArgumentOutOfRangeException(nameof(mistake)),
            },
        });

    [Theory]
    [InlineData(3, 2, 4, 3)]
    [InlineData(9, 0, 4, 3)]
    [InlineData(-1, 4, 4, 3)]
    [InlineData(4, 0, 2, 3)]
    [InlineData(4, 0, 4, 25)]
    public async Task A_layout_the_grid_cannot_hold_is_refused(int x, int y, int width, int height) =>
        await AssertRefused(new TileDefinition("Tests.Probe", "Broken tile", x, y, width, height));

    [Theory]
    [InlineData("Tests.Probe")]
    [InlineData("Tests.Source")]
    public async Task Properties_of_another_type_than_the_components_are_refused(string component) =>
        await AssertRefused(new TileDefinition(component, "Broken tile", 4, 0, 4, 3) { Properties = new { Name = "anonymous", Count = 1 } });

    [Fact]
    public async Task A_data_source_tile_without_a_view_asks_to_be_configured()
    {
        using var harness = new LoaderHarness();

        var result = await Ensure(harness, new DashboardDefinition("Tests.Sales", "Sales", [new("Tests.Source", "No view yet", 0, 0, 4, 3)]));

        Assert.Equal(TileState.NeedsConfiguration, (await harness.Load(1, result.DashboardId)).State);
    }

    /// <summary>Checks that a dashboard of one good tile, 4 by 3 at the top left, and a broken one is refused by the broken tile's title and stores nothing.</summary>
    /// <param name="broken">The broken tile, titled "Broken tile".</param>
    private static async Task AssertRefused(TileDefinition broken)
    {
        using var harness = new LoaderHarness();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            Ensure(harness, new DashboardDefinition("Tests.Sales", "Sales", [new("Tests.Probe", "Good tile", 0, 0, 4, 3), broken])));

        Assert.Contains("Broken tile", exception.Message, StringComparison.Ordinal);
        Assert.Empty(harness.Tiles.Dashboards);
        Assert.Equal(0, harness.Tiles.Count);
    }

    /// <summary>Runs the provisioner in a scope of its own, as a request would.</summary>
    /// <param name="harness">The services with the store in memory.</param>
    /// <param name="definition">The dashboard.</param>
    /// <returns>What the provisioner did.</returns>
    private static async Task<DashboardProvisionResult> Ensure(LoaderHarness harness, DashboardDefinition definition)
    {
        using var scope = harness.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(definition, CancellationToken.None);
    }
}
