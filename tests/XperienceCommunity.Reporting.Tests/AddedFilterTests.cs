using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Filters that editors add to one dashboard, from the dimensions that offer one: their choices, what they narrow, and when they can be taken away.</summary>
public class AddedFilterTests
{
    private const string Country = "Tests.Country";
    private const string Product = "Tests.Product";
    private const string Channel = "Tests.Channel";
    private const string SalesNumber = """{"kind":"Number","measures":["Sales"]}""";
    private const string SalesByCountry = """{"kind":"Bar","measures":["Sales"],"groupBy":["Country"]}""";
    private const string ReturnsNumber = """{"kind":"Number","measures":["Returns"]}""";

    /// <summary>Dashboard 1 with tile 1 over sales, tile 2 over returns and tile 3, a widget without filters; view 1 shows them all.</summary>
    /// <param name="added">The filters added to the dashboard.</param>
    /// <param name="view">What tile 1 shows.</param>
    /// <param name="rules">The rules of view 1; null for none.</param>
    /// <returns>The harness, with a user who has every permission signed in.</returns>
    private static LoaderHarness With(string[] added, string view = SalesNumber, Dictionary<string, ViewFilterRule>? rules = null)
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new(1, "Tests.Shop", "Shop", 30) { AddedFilters = added });
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        harness.Tiles.AddSource(2, ReturnsNumber, "Tests.Returns");
        harness.Tiles.Add(3, widget: "Tests.ProbeWithoutFilters");
        harness.Tiles.Views[1] = [new(1, "Team", [new(1, 0, 0, 4, 3), new(2, 4, 0, 4, 3), new(3, 8, 0, 4, 3)], [], [], IsRestricted: false) { Filters = rules ?? [] }];
        harness.Sales.Sales =
        [
            new(new(2026, 6, 10), "Tea", Channel: "web", Country: "DE"),
            new(new(2026, 6, 11), "Tea", Channel: "web", Country: "DE"),
            new(new(2026, 6, 12), "Coffee", Channel: "shop", Country: "FR"),
            new(new(2026, 6, 13), "Coffee", Channel: "web"),
            new(new(2026, 6, 13), "Coffee", Channel: "web", Country: ""),
        ];
        harness.Sales.Returns = [new(null, "Tea", Channel: "web", Country: "de"), new(null, "Cup", Channel: "web", Country: "US")];
        return harness;
    }

    /// <summary>Lists the tiles and filters as the dashboard's page does.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="viewId">The view; 0 for the whole dashboard.</param>
    /// <returns>The page's answer.</returns>
    private static async Task<TileListResult> Open(LoaderHarness harness, int viewId = 0)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return (await page.ListTiles(new DraftArguments { ViewId = viewId }, CancellationToken.None)).Result;
    }

    /// <summary>Lists the choices of a filter as "value=label".</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="filter">The filter's identifier.</param>
    /// <returns>The choices, joined; null when the page doesn't offer the filter.</returns>
    private static async Task<string?> Choices(LoaderHarness harness, string filter) =>
        (await Open(harness)).Filters.SingleOrDefault(offered => offered.Identifier == filter) is { } found ? string.Join("|", found.Options.Select(option => $"{option.Value}={option.Label}")) : null;

    /// <summary>Loads the number of a tile.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="tileId">The tile.</param>
    /// <param name="filters">The chosen values.</param>
    /// <param name="viewId">The view; null for the whole dashboard.</param>
    /// <returns>The number; null when the tile shows something else.</returns>
    private static async Task<decimal?> Number(LoaderHarness harness, int tileId, Dictionary<string, IReadOnlyList<string>>? filters = null, int? viewId = null)
    {
        harness.Permissions.Denied.Remove("Tests.Returns");
        using var scope = harness.Services.CreateScope();
        var outcome = await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(1, tileId, LoaderHarness.AllowedAll(),
            LoaderHarness.Today.AddDays(-6), LoaderHarness.Today, filters ?? [], canUpdate: true, CancellationToken.None, viewId: viewId);
        return (outcome.Result as KpiResult)?.Value;
    }

    // Bugs: two data sources that offer one filter give two, one of them isn't narrowed, a tile that can't follow it doesn't say so, or two filters of one name become one.
    [Fact]
    public async Task One_filter_narrows_every_tile_that_offers_it_and_the_others_do_not_name_it()
    {
        using var harness = With([Country]);

        var page = await Open(harness);
        Dictionary<string, IReadOnlyList<string>> germany = new() { [Country] = ["DE"] };

        Assert.Equal("Sale country", Assert.Single(page.Filters, filter => filter.Identifier != Channel).DisplayName);
        Assert.Equal([true, true, false], page.Tiles.Select(tile => tile.Filters.Contains(Country)));
        Assert.Equal([5m, 2m], [await Number(harness, 1), await Number(harness, 2)]);
        Assert.Equal([2m, 1m], [await Number(harness, 1, germany), await Number(harness, 2, germany)]);

        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { AddedFilters = [Country, Product] };
        Assert.Equal([Country, Product], (await Open(harness)).Filters.Select(filter => filter.Identifier).Where(filter => filter != Channel).Order());
    }

    // Bug: every site gets filters nobody chose, or a value sent for one that wasn't added narrows a tile.
    [Fact]
    public async Task A_filter_nobody_added_does_nothing()
    {
        using var harness = With([]);

        Assert.Equal([Channel], (await Open(harness)).Filters.Select(filter => filter.Identifier));
        Assert.Equal(5m, await Number(harness, 1, new() { [Country] = ["DE"] }));
    }

    // Bugs: values are missing or come twice, blanks can't be chosen, or a person reads values of a tile they can't see or that a developer keeps from them.
    [Theory]
    [InlineData(false, null, "FR=FR|DE=Germany|US=US|=(none)")]
    [InlineData(true, null, "FR=FR|DE=Germany|=(none)")]
    [InlineData(false, "shop", "FR=FR")]
    [InlineData(false, "", "")]
    public async Task The_choices_are_the_values_the_person_can_see(bool returnsHidden, string? limit, string expected)
    {
        using var harness = With([Country]);
        harness.Limits.Channels = _ => limit?.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (returnsHidden)
        {
            harness.Permissions.Denied.Add("Tests.Returns");
        }

        Assert.Equal(expected, await Choices(harness, Country));
    }

    // Bug: a value that is kept from a person's list still filters when it is sent by hand, which tells them it exists.
    [Fact]
    public async Task A_value_outside_the_choices_is_refused()
    {
        using var harness = With([Country]);
        harness.Limits.Channels = _ => ["shop"];

        Assert.Null(await Number(harness, 1, new() { [Country] = ["DE"] }));
        Assert.Equal(1m, await Number(harness, 1, new() { [Country] = ["FR"] }));
    }

    // Bugs: "(none)" finds nothing, misses empty texts, or drops the value chosen with it.
    [Theory]
    [InlineData("", 2)]
    [InlineData(",FR", 3)]
    public async Task Rows_without_a_value_can_be_chosen(string values, int expected)
    {
        using var harness = With([Country]);

        Assert.Equal(expected, await Number(harness, 1, new() { [Country] = values.Split(',') }));
    }

    // Bug: a data source that fails keeps the whole dashboard from opening.
    [Fact]
    public async Task A_data_source_that_fails_only_costs_its_own_values()
    {
        using var harness = With([Country]);
        harness.Sales.Returns = null!;

        Assert.Equal("FR=FR|DE=Germany|=(none)", await Choices(harness, Country));
    }

    // Bugs: every slow filter holds up the page for the whole time limit again, or a filter after a slow one loses the values the cache holds.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_slow_filter_does_not_hold_up_the_others(bool isCached)
    {
        using var harness = With([Product]);
        harness.Services.GetRequiredService<IOptions<ReportingOptions>>().Value.TileTimeout = TimeSpan.FromSeconds(1);
        string? products = isCached ? await Choices(harness, Product) : string.Empty;
        int loads = harness.Sales.Loads;
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { AddedFilters = [Country, Product] };
        harness.Sales.Hangs = true;

        Assert.Equal(products, await Choices(harness, Product));
        Assert.Equal(1, harness.Sales.Loads - loads);
    }

    // Bug: a view locked to a value shows other numbers than the value chosen by hand, or a choice opens the lock.
    [Fact]
    public async Task A_view_can_lock_an_added_filter()
    {
        using var harness = With([Country], rules: new() { [Country] = new(ViewFilterMode.Locked, ["DE"]) });

        Assert.Equal(2m, await Number(harness, 1, viewId: 1));
        Assert.Equal(1m, await Number(harness, 2, viewId: 1));
        Assert.Equal(2m, await Number(harness, 1, new() { [Country] = ["FR"] }, viewId: 1));
    }

    // Bug: an email ignores an added filter its reader saved, or doesn't say that its numbers are filtered.
    [Fact]
    public async Task An_email_applies_and_names_an_added_filter()
    {
        using var harness = With([Country]);
        harness.Sales.Sales = [.. Enumerable.Repeat(new Sale(new(2026, 6, 14), "Tea", Country: "DE"), 41), new(new(2026, 6, 14), "Tea", Country: "FR")];
        EmailReportTests.Subscribe(harness, 1, [SystemPermissions.VIEW, "Tests.Secret", "Tests.Returns"], filters: new() { [Country] = ["DE"] });

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains("41", text, StringComparison.Ordinal);
        Assert.Contains("Sale country: Germany", text, StringComparison.Ordinal);
    }

    // Bugs: two dashboards with different added filters share one cached result, so one shows the other's numbers; or a chart on a dashboard without the
    // filter is split by values nobody sees there.
    [Fact]
    public async Task Dashboards_with_other_filters_do_not_share_results()
    {
        using var harness = With([Country], """{"kind":"Bar","measures":["Returns"],"groupBy":["Product"]}""");
        harness.Sales.Returns = [new(null, "x", Country: "x"), new(null, "x", Country: "y"), new(null, "y", Country: "x"), new(null, "y", Country: "y"), new(null, "y", Country: "y")];
        harness.Tiles.Dashboards.Add(new(2, "Tests.Other", "Other", 30) { AddedFilters = [Product] });
        harness.Tiles.AddSource(4, ReturnsNumber, "Tests.Returns");
        var tile = (await harness.Tiles.Find(4, CancellationToken.None))!;
        await harness.Tiles.ReplaceTiles(2, [tile with { DashboardId = 2, Placement = tile.Placement with { TileId = -1 } }], [], CancellationToken.None);
        int other = Assert.Single(await harness.Tiles.List(2, CancellationToken.None)).Placement.TileId;
        using var scope = harness.Services.CreateScope();
        async Task<decimal?> Of(int dashboard, int tileId, string filter) => ((await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(dashboard, tileId, LoaderHarness.AllowedAll(),
            LoaderHarness.Today, LoaderHarness.Today, new Dictionary<string, IReadOnlyList<string>> { [filter] = ["x"] }, true, CancellationToken.None)).Result as KpiResult)?.Value;

        Assert.Equal([2m, 2m], [await Of(1, 2, Country), await Of(2, other, Product)]);
        harness.Sales.Returns = [];
        Assert.Equal(2m, await Of(1, 2, Country));
    }

    // Bug: charts change on every dashboard once a developer offers a filter, because bars of one name are split by the filter's values.
    [Theory]
    [InlineData(false, "Germany=3|FR=1", false)]
    [InlineData(true, "Germany (DE)=2|Germany (Germany)=1|FR=1", true)]
    public async Task Bars_stand_for_the_filter_only_where_it_was_added(bool added, string expected, bool selectable)
    {
        using var harness = With(added ? [Country] : [], SalesByCountry);
        harness.Sales.Sales = [.. new[] { "DE", "DE", "Germany", "FR" }.Select(country => new Sale(new(2026, 6, 10), "Tea", Country: country))];

        var bars = Assert.IsType<BreakdownResult>((await harness.Load()).Result);

        Assert.Equal(selectable, bars.Filter is not null);
        Assert.Equal(expected.Split('|').Order(), bars.Rows.Select(bar => $"{bar.Label}={bar.Value:0}").Order());
    }

    // Bug: a dashboard doesn't open, or a view locked to a team silently shows everything, after the extender with the field was removed.
    [Fact]
    public async Task A_dashboard_opens_without_a_filter_that_no_longer_exists_and_says_so()
    {
        using var harness = With(["Tests.Gone"], rules: new() { ["Tests.Gone"] = new(ViewFilterMode.Locked, ["x"]) });

        var gone = Assert.Single((await Open(harness, viewId: 1)).Filters, filter => filter.Identifier == "Tests.Gone");

        Assert.True(gone.Rule!.IsLocked);
        Assert.Contains("removed", gone.DisplayName, StringComparison.Ordinal);
        Assert.DoesNotContain((await Open(harness, viewId: 1)).Tiles, tile => tile.Filters.Contains("Tests.Gone"));
        Assert.Equal(5m, await Number(harness, 1, viewId: 1));
        Assert.DoesNotContain((await Open(harness)).Filters, filter => filter.Identifier == "Tests.Gone");
    }

    // Bugs: taking a filter away silently opens a view or a tile that depends on it, or a filter no tile offers can be added by hand.
    [Theory]
    [InlineData(null, null, Country, null)]
    [InlineData(null, null, "", null)]
    [InlineData(null, null, "Tests.Country,Tests.Region", "Tests.Region")]
    [InlineData("Locked", null, "", "Team")]
    [InlineData("Preset", null, "", "Team")]
    [InlineData("Locked", null, Country, null)]
    [InlineData(null, "Fixed", "", "Tile 1")]
    [InlineData(null, "Ignore", "", null)]
    public async Task A_filter_that_is_in_use_can_not_be_taken_away(string? view, string? tile, string chosen, string? named)
    {
        using var harness = With([Country], rules: view is null ? null : new() { [Country] = new(Enum.Parse<ViewFilterMode>(view), ["DE"]) });
        var tiles = await harness.Tiles.List(1, CancellationToken.None);
        string? rule = tile is null ? null : FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(Enum.Parse<TileFilterMode>(tile), tile == "Fixed" ? ["DE"] : []) });
        await harness.Tiles.ReplaceTiles(1, [.. tiles.Select(saved => saved.Placement.TileId == 1 ? saved with { Title = "Tile 1", Filters = rule } : saved)], [.. harness.Tiles.Views[1]], CancellationToken.None);
        using var scope = harness.Services.CreateScope();
        var page = new SettingsPage(harness.Tiles, scope.ServiceProvider.GetRequiredService<TileFilters>(), harness.Registry);

        string? problem = await page.FindProblem(harness.Tiles.Dashboards[0], chosen.Split(',', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(named is null, problem is null);
        Assert.Contains(named ?? string.Empty, problem ?? string.Empty, StringComparison.Ordinal);
    }

    // Bug: General offers a field no tile can filter by, or misses one.
    [Fact]
    public async Task General_offers_the_fields_of_the_saved_tiles()
    {
        using var harness = With([]);
        using var scope = harness.Services.CreateScope();
        var page = new SettingsPage(harness.Tiles, scope.ServiceProvider.GetRequiredService<TileFilters>(), harness.Registry);

        Assert.Equal([Country, Product], (await page.Offered(harness.Tiles.Dashboards[0])).Select(filter => filter.Identifier).Order());
    }

    // Bugs: a dashboard in code can't have extra filters or loses them on the way to code, a tile rule for one that wasn't added is stored, or replacing
    // a dashboard drops the filter an editor's view depends on.
    [Fact]
    public async Task A_definition_can_add_filters_and_keeps_those_of_editors()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var provisioner = scope.ServiceProvider.GetRequiredService<DashboardProvisioner>();
        static DashboardDefinition Define(params string[] filters) => new("Tests.Shop", "Shop",
            [new("Tests.Sales", "Sales", 0, 0, 4, 3) { View = ReportView.Number("Sales"), Filters = new Dictionary<string, TileFilter> { [Country] = TileFilter.Fixed("DE") } }])
        {
            AddedFilters = filters,
        };

        Assert.Contains(Country, (await Assert.ThrowsAsync<ArgumentException>(() => provisioner.Ensure(Define(), CancellationToken.None))).Message, StringComparison.Ordinal);
        Assert.Contains("Tests.Nothing", (await Assert.ThrowsAsync<ArgumentException>(() => provisioner.Ensure(Define(Country, "Tests.Nothing"), CancellationToken.None))).Message, StringComparison.Ordinal);
        await provisioner.Ensure(Define(Country), CancellationToken.None);
        var code = await scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>().GetCode("Tests.Shop", CancellationToken.None);

        Assert.Null(code!.Problems);
        Assert.Contains($"AddedFilters = [\"{Country}\"]", code.Code, StringComparison.Ordinal);
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { AddedFilters = [Country, Product] };
        await provisioner.Replace(Define(Country), CancellationToken.None);
        Assert.Equal([Country, Product], harness.Tiles.Dashboards[0].AddedFilters);
    }

    // Bug: an assistant that reads a dashboard and saves it back is refused, or opens tiles with fixed values of an added filter.
    [Fact]
    public async Task An_assistant_can_save_back_a_dashboard_with_an_added_filter()
    {
        using var harness = With([Country]);
        harness.Tiles.Views.Clear();
        var tile = (await harness.Tiles.Find(1, CancellationToken.None))! with { Title = "Sales", Filters = FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(TileFilterMode.Fixed, ["DE"]) }) };
        await harness.Tiles.ReplaceTiles(1, [tile], [], CancellationToken.None);
        using var scope = harness.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();

        var saved = await assistant.Save((await assistant.GetDashboard("Tests.Shop", CancellationToken.None))!, replace: true, CancellationToken.None);

        Assert.Null(saved.Problems);
        Assert.Equal([Country], harness.Tiles.Dashboards[0].AddedFilters);
        Assert.Equal(["DE"], Assert.Single(await harness.Tiles.List(1, CancellationToken.None)).FindFilter(Country)!.Values);
    }

    /// <summary>The General form without what draws and writes it.</summary>
    /// <param name="tiles">Reads the dashboard's tiles and views.</param>
    /// <param name="filters">Tells which filters a tile offers.</param>
    /// <param name="registry">Names the filters.</param>
    private sealed class SettingsPage(ITileStore tiles, TileFilters filters, ReportRegistry registry)
        : DashboardSettingsPageBase(null!, null!, null!, null!, null!, tiles, filters, null!, registry, null!, null!)
    {
        /// <inheritdoc />
        protected override int? DashboardId => 1;

        /// <summary>Says why the chosen filters can't be saved.</summary>
        /// <param name="dashboard">The dashboard.</param>
        /// <param name="chosen">The filters.</param>
        /// <returns>The message; null when they can be saved.</returns>
        public Task<string?> FindProblem(StoredDashboard dashboard, IReadOnlyList<string> chosen) => FindAddedProblem(dashboard, chosen);

        /// <summary>Lists the filters the form offers.</summary>
        /// <param name="dashboard">The dashboard.</param>
        /// <returns>The filters.</returns>
        public Task<IReadOnlyList<ReportFilterRegistration>> Offered(StoredDashboard dashboard) => Addable(dashboard);
    }
}
