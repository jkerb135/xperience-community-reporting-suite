using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The ready-made tiles of the Add tile dialog: what is offered, what is stored, and which ones stop the site.</summary>
public class ReadyMadeTileTests
{
    /// <summary>A ready-made tile of the test data source.</summary>
    private static readonly ReadyMadeTile Sample = new("Tests.Sample", "Samples", "Count by day", "Tests.Source")
    {
        Description = "One line.",
        View = ReportView.Line(["Count"], ReportGrain.Week),
        Width = 7,
        Height = 6,
    };

    /// <summary>Adds a ready-made tile to dashboard 1 at the first free spot.</summary>
    /// <param name="harness">The services and tiles.</param>
    /// <param name="identifier">The ready-made tile's identifier.</param>
    /// <param name="permitted">Whether the user has every permission.</param>
    /// <returns>The stored tile, or why it was refused.</returns>
    private static async Task<(StoredTile? Tile, string? Problem)> Add(LoaderHarness harness, string identifier, bool permitted = true)
    {
        using var scope = harness.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DashboardCommands>()
            .AddTile(1, true, identifier, null, _ => Task.FromResult(permitted), CancellationToken.None, readyMade: true);
    }

    /// <summary>Loads a tile the user added and didn't save.</summary>
    /// <param name="harness">The services and tiles.</param>
    /// <param name="tile">The tile.</param>
    /// <returns>The outcome.</returns>
    private static async Task<TileOutcome> Load(LoaderHarness harness, StoredTile tile)
    {
        using var scope = harness.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(1, tile.Placement.TileId, 42, LoaderHarness.Today, LoaderHarness.Today,
            new Dictionary<string, string?>(), _ => Task.FromResult(true), _ => Task.FromResult(true), true, CancellationToken.None, draft: tile);
    }

    /// <summary>Lists what the dialog offers under the headings of ready-made tiles.</summary>
    /// <param name="harness">The services.</param>
    /// <param name="permitted">Whether the user has every permission.</param>
    /// <returns>The offered ready-made tiles.</returns>
    private static async Task<IReadOnlyList<PickerItem>> Offered(LoaderHarness harness, bool permitted = true)
    {
        using var scope = harness.Services.CreateScope();
        var items = await scope.ServiceProvider.GetRequiredService<DashboardCommands>().ListAddable(_ => Task.FromResult(permitted));
        return [.. items.Where(item => item.Group is not null)];
    }

    // Bug: a ready-made tile is stored without its view, settings or size, so it asks to be configured like an empty one.
    [Fact]
    public async Task A_ready_made_tile_is_stored_with_everything_it_brings()
    {
        var widget = new ReadyMadeTile("Tests.SampleWidget", "Samples", "A widget", "Tests.Probe") { Properties = new ProbeProperties { Name = "Chosen" } };
        using var harness = new LoaderHarness(options =>
        {
            options.ReadyMadeTiles.Add(Sample);
            options.ReadyMadeTiles.Add(widget);
        });
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));

        var (stored, _) = await Add(harness, Sample.Identifier);
        var (addedWidget, _) = await Add(harness, widget.Identifier);
        await Load(harness, addedWidget!);

        Assert.Equal((1, "Count by day", "One line.", "Tests.Source"), (stored!.DashboardId, stored.Title, stored.Description, stored.ComponentIdentifier));
        Assert.Equal((7, 6), (stored.Placement.Width, stored.Placement.Height));
        await Load(harness, stored);
        Assert.Equal(ReportGrain.Week, harness.Source.Queries[0].GroupBy[0].Grain);
        Assert.Equal("Chosen", harness.Probe.LastProperties!.Name);
    }

    // Bug: a tile that comes with the library can't be added, is named after contacts on a site with profiles, or asks to be configured.
    [Theory]
    [InlineData(false, "New contacts")]
    [InlineData(true, "New profiles")]
    public async Task Every_tile_of_the_library_can_be_added_and_needs_no_configuration(bool customerDataPlatform, string first)
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness { CustomerDataPlatform = customerDataPlatform };
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));

        var offered = await Offered(harness);

        Assert.Equal(BuiltInTiles.All.Select(tile => tile.Identifier), offered.Select(item => item.Identifier));
        Assert.Equal(first, offered[0].Name);
        foreach (var item in offered)
        {
            var (tile, problem) = await Add(harness, item.Identifier);
            Assert.Null(problem);
            var outcome = await Load(harness, tile!);

            // There is no database here, so a tile that got as far as reading data ends in an error.
            Assert.Equal((item.Identifier, TileState.Error), (item.Identifier, outcome.State));
        }
    }

    // Bug: the dialog offers a tile that then says "no permission" or "not available", or a direct call adds one it doesn't offer.
    [Theory]
    [InlineData("Tests.Source", false, true, true)]
    [InlineData("Tests.Source", false, false, false)]
    [InlineData("Tests.WithCdp", false, true, false)]
    [InlineData("Tests.WithCdp", true, true, true)]
    [InlineData("Tests.WithoutCdp", true, true, false)]
    public async Task Only_a_tile_whose_data_the_user_can_use_is_offered_and_added(string component, bool customerDataPlatform, bool permitted, bool expected)
    {
        using var harness = new LoaderHarness(options =>
        {
            options.ReadyMadeTiles.Clear();
            options.ReadyMadeTiles.Add(Sample with { ComponentIdentifier = component });
        })
        { CustomerDataPlatform = customerDataPlatform };

        var offered = await Offered(harness, permitted);
        var (tile, problem) = await Add(harness, Sample.Identifier, permitted);

        Assert.Equal(expected, offered.Count == 1);
        Assert.Equal(expected ? null : DashboardCommands.NotUsableMessage, problem);
        Assert.Equal(expected, tile is not null);
    }

    // Bug: a wrong ready-made tile is found only when a marketer adds it, or the developer has to restart once per mistake.
    [Fact]
    public void The_site_does_not_start_with_wrong_ready_made_tiles_and_names_each_of_them()
    {
        ReadyMadeTile[] wrong =
        [
            Sample with { Identifier = "not a code name" },
            Sample with { Identifier = "Tests.NoGroup", Group = " " },
            Sample with { Identifier = "Tests.NoComponent", ComponentIdentifier = "Tests.Missing" },
            Sample with { Identifier = "Tests.NoMeasure", View = ReportView.Line(["Missing"]) },
            Sample with { Identifier = "Tests.NoView", View = null },
            Sample with { Identifier = "Tests.WrongProperties", ComponentIdentifier = "Tests.Probe", View = null, Properties = new ActivitiesSettings() },
            Sample with { Identifier = "Tests.TooWide", Width = 13 },
            Sample with { Identifier = "Tests.TooSmall", ComponentIdentifier = "Tests.Probe", View = null, Width = 1 },
            Sample with { Identifier = "Tests.Twice" },
        ];
        using var harness = new LoaderHarness(options =>
        {
            foreach (var tile in wrong.Append(Sample with { Identifier = "TESTS.twice" }))
            {
                options.ReadyMadeTiles.Add(tile);
            }
        });

        var failure = Assert.Throws<OptionsValidationException>(() => harness.Services.GetRequiredService<IStartupValidator>().Validate());

        Assert.All(wrong, tile => Assert.Single(failure.Failures, problem => problem.Contains($"'{tile.Identifier}'", StringComparison.Ordinal)));
        Assert.Equal(wrong.Length, failure.Failures.Count());
    }

    // Bug: a site can't take a tile of the library out of the dialog, or its own tile replaces the others.
    [Fact]
    public async Task A_site_adds_its_own_tiles_and_removes_those_of_the_library()
    {
        using var harness = new LoaderHarness(options =>
        {
            options.ReadyMadeTiles.Remove(options.ReadyMadeTiles.Single(tile => tile.Identifier == "XperienceReporting.TopLandingPages"));
            options.ReadyMadeTiles.Add(Sample);
        });

        var offered = await Offered(harness);

        Assert.Equal(BuiltInTiles.All.Count, offered.Count);
        Assert.DoesNotContain(offered, item => item.Identifier == "XperienceReporting.TopLandingPages");
        Assert.Equal(("Tests.Sample", "Samples"), (offered[^1].Identifier, offered[^1].Group));
    }
}
