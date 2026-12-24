using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The ready-made tiles of the Add tile dialog: what is offered, what is stored, and which ones stop the site.</summary>
public class ReadyMadeTileTests
{
    /// <summary>A ready-made tile of the test data source.</summary>
    private static readonly ReadyMadeTile sample = new("Tests.Sample", "Samples", "Count by day", "Tests.Source")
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
        return await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(1, tile.Placement.TileId, LoaderHarness.AllowedAll(), LoaderHarness.Today, LoaderHarness.Today,
            new Dictionary<string, IReadOnlyList<string>>(), true, CancellationToken.None, draft: tile);
    }

    /// <summary>Turns every optional data source on.</summary>
    /// <param name="options">The options.</param>
    private static void IncludeAll(ReportingOptions options) => options.IncludeDigitalCommerce("USD").IncludeEmailMarketing().IncludeMembers();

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
            options.ReadyMadeTiles.Add(sample);
            options.ReadyMadeTiles.Add(widget);
        });
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));

        var (stored, _) = await Add(harness, sample.Identifier);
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
        using var harness = new LoaderHarness(IncludeAll) { CustomerDataPlatform = customerDataPlatform };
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
            options.ReadyMadeTiles.Add(sample with { ComponentIdentifier = component });
        })
        { CustomerDataPlatform = customerDataPlatform };

        var offered = await Offered(harness, permitted);
        var (tile, problem) = await Add(harness, sample.Identifier, permitted);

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
            sample with { Identifier = "not a code name" },
            sample with { Identifier = "Tests.NoGroup", Group = " " },
            sample with { Identifier = "Tests.NoComponent", ComponentIdentifier = "Tests.Missing" },
            sample with { Identifier = "Tests.NoMeasure", View = ReportView.Line(["Missing"]) },
            sample with { Identifier = "Tests.NoView", View = null },
            sample with { Identifier = "Tests.WrongProperties", ComponentIdentifier = "Tests.Probe", View = null, Properties = new ActivitiesSettings() },
            sample with { Identifier = "Tests.TooWide", Width = 13 },
            sample with { Identifier = "Tests.TooSmall", ComponentIdentifier = "Tests.Probe", View = null, Width = 1 },
            sample with { Identifier = "Tests.Twice" },
        ];
        using var harness = new LoaderHarness(options =>
        {
            foreach (var tile in wrong.Append(sample with { Identifier = "TESTS.twice" }))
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
            IncludeAll(options);
            options.ReadyMadeTiles.Remove(options.ReadyMadeTiles.Single(tile => tile.Identifier == "XperienceReporting.TopLandingPages"));
            options.ReadyMadeTiles.Add(sample);
        });

        var offered = await Offered(harness);

        Assert.Equal(BuiltInTiles.All.Count, offered.Count);
        Assert.DoesNotContain(offered, item => item.Identifier == "XperienceReporting.TopLandingPages");
        Assert.Equal(("Tests.Sample", "Samples"), (offered[^1].Identifier, offered[^1].Group));
    }

    // Bug: a data source a site took out is still offered, can be added by a direct call, or takes its saved tiles down with it; a typo in its name goes unnoticed.
    [Fact]
    public async Task An_excluded_data_source_cannot_be_added_but_its_tiles_stay()
    {
        using var harness = new LoaderHarness(options => options.Exclude("tests.source"));
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"]}""");
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();

        Assert.DoesNotContain(await commands.ListAddable(_ => Task.FromResult(true)), item => item.Identifier == "Tests.Source");
        Assert.Null((await commands.AddTile(1, true, "Tests.Source", null, _ => Task.FromResult(true), CancellationToken.None)).Tile);
        Assert.Equal(TileState.Loaded, (await harness.Load()).State);

        var check = new ReadyMadeTileCheck(harness.Registry, new TileLayoutRules(harness.Registry));
        Assert.Contains("'Tests.Sorce'", Assert.Single(check.Validate(null, new ReportingOptions().Exclude("Tests.Sorce")).Failures!), StringComparison.Ordinal);
    }

    // Bug: a site without a store offers store tiles, a direct call adds one anyway, or turning one feature on leaves out or adds another's tiles.
    [Theory]
    [InlineData(null, 15)]
    [InlineData("store", 24, OrdersSource.Identifier, ProductsSoldSource.Identifier)]
    [InlineData("emails", 18, EmailsSource.Identifier)]
    [InlineData("members", 17, MembersSource.Identifier)]
    [InlineData("excluded members", 15)]
    public async Task Tiles_of_an_optional_feature_can_be_added_only_when_the_site_includes_it(string? feature, int readyMade, params string[] included)
    {
        using var harness = new LoaderHarness(options => _ = feature switch
        {
            "store" => options.IncludeDigitalCommerce("USD"),
            "emails" => options.IncludeEmailMarketing(),
            "members" => options.IncludeMembers(),
            "excluded members" => options.Exclude(MembersSource.Identifier).IncludeMembers(),
            _ => options,
        });
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        string[] optional = [OrdersSource.Identifier, ProductsSoldSource.Identifier, EmailsSource.Identifier, MembersSource.Identifier];
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();

        var offered = await commands.ListAddable(_ => Task.FromResult(true));
        Assert.Equal(readyMade, offered.Count(item => item.Group is not null));
        Assert.Equal(included.Order(), offered.Where(item => item.Group is null).Select(item => item.Identifier).Intersect(optional).Order());

        foreach (string source in optional)
        {
            var (tile, _) = await commands.AddTile(1, true, source, null, _ => Task.FromResult(true), CancellationToken.None);
            Assert.Equal((source, included.Contains(source)), (source, tile is not null));
        }

        foreach (var readyMadeTile in BuiltInTiles.All.Where(tile => optional.Contains(tile.ComponentIdentifier)))
        {
            var (tile, _) = await Add(harness, readyMadeTile.Identifier);
            Assert.Equal((readyMadeTile.Identifier, included.Contains(readyMadeTile.ComponentIdentifier)), (readyMadeTile.Identifier, tile is not null));
        }
    }

    // Bug: turning the store off breaks the store tiles people already have, or shows their euros as dollars.
    [Fact]
    public async Task A_saved_tile_still_loads_after_its_feature_is_no_longer_included()
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Amount"]}""");
        harness.Source.AnswerWith([731.5m]);
        var orders = new StoredTile(1, ReportComponentKind.DataSource, OrdersSource.Identifier, """{"kind":"Number","measures":["Orders"]}""", null) { Title = "Orders" };

        // There is no database here, so a tile that got as far as reading data ends in an error.
        Assert.Equal(TileState.Error, (await Load(harness, orders)).State);
        Assert.Equal(ReportFormat.Number, Assert.IsType<KpiResult>((await harness.Load()).Result).Format);
    }

    // Bug: a site whose own ready-made tile uses orders doesn't start once the store is off, or offers a tile that can't be added.
    [Fact]
    public async Task A_sites_own_tile_of_a_feature_that_is_not_included_is_not_offered_and_does_not_stop_the_site()
    {
        using var harness = new LoaderHarness(options =>
        {
            options.ReadyMadeTiles.Clear();
            options.ReadyMadeTiles.Add(new("Tests.Orders", "Samples", "Orders", OrdersSource.Identifier) { View = ReportView.Number("Orders") });
        });

        harness.Services.GetRequiredService<IStartupValidator>().Validate();

        Assert.Empty(await Offered(harness));
    }

    // Bug: an AI assistant builds a store dashboard on a site without a store, or can't save a dashboard that already has a store tile.
    [Fact]
    public async Task An_assistant_uses_a_feature_that_is_not_included_only_on_a_dashboard_that_has_it()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Old", "Old", 30));
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Orders"]}""", OrdersSource.Identifier);
        using var scope = harness.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();

        var created = await assistant.Save(new AssistantDashboard("Tests.New", "New", 30, null, [Tile(OrdersSource.Identifier)]), false, CancellationToken.None);
        var replaced = await assistant.Save(new AssistantDashboard("Tests.Old", "Old", 30, null, [Tile(OrdersSource.Identifier)]), true, CancellationToken.None);
        var added = await assistant.Save(new AssistantDashboard("Tests.Old", "Old", 30, null, [Tile(OrdersSource.Identifier), Tile(ProductsSoldSource.Identifier)]), true, CancellationToken.None);

        Assert.DoesNotContain(assistant.ListComponents(), component => component.Identifier == OrdersSource.Identifier);
        Assert.Contains(OrdersSource.Identifier, Assert.Single(created.Problems!), StringComparison.Ordinal);
        Assert.Null(replaced.Problems);
        Assert.Contains(ProductsSoldSource.Identifier, Assert.Single(added.Problems!), StringComparison.Ordinal);

        static AssistantTile Tile(string source) => new() { Component = source, Title = "Orders", View = new() { Kind = "number", Measures = ["Orders"] } };
    }
}
