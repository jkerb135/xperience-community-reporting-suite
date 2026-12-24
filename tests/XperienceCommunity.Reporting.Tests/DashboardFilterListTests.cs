using System.Text.Json;

using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The filters of a dashboard, also those that dimensions offer: their choices, what they narrow, and when they can be taken away.</summary>
public class DashboardFilterListTests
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
    /// <param name="byAnyItem">Whether chart items also filter by filters the dashboard doesn't have.</param>
    /// <returns>The harness, with a user who has every permission signed in.</returns>
    private static LoaderHarness With(string[] added, string view = SalesNumber, Dictionary<string, ViewFilterRule>? rules = null, bool byAnyItem = false)
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new(1, "Tests.Shop", "Shop", 30) { Filters = added, FiltersByAnyItem = byAnyItem });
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

    /// <summary>Runs commands of the dashboard's page as the signed-in user, in a request of their own.</summary>
    /// <typeparam name="T">What the commands give.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="commands">The commands.</param>
    /// <returns>Their answer.</returns>
    private static async Task<T> OnPage<T>(LoaderHarness harness, Func<DashboardPage, Task<ICommandResponse<T>>> commands)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return (await commands(page)).Result;
    }

    /// <summary>Applies filters in edit mode.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="filters">The filters.</param>
    /// <param name="byAnyItem">Whether any chart item is to filter.</param>
    /// <param name="values">The values the dashboard is to open with; null keeps those there are.</param>
    /// <returns>Why they were refused; null when the editor's unsaved changes have them.</returns>
    private static async Task<string?> Apply(LoaderHarness harness, string[] filters, bool byAnyItem = false, Dictionary<string, string[]>? values = null)
    {
        var answer = await OnPage(harness, page => page.SaveFilters(new SaveFiltersArguments { Filters = filters, ByAnyItem = byAnyItem, Values = values }, CancellationToken.None));
        Assert.Equal(answer.Saved, answer.Message is null);
        return answer.Message;
    }

    /// <summary>Lists the tiles and filters as the page does.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="draft">Whether as in edit mode.</param>
    /// <returns>The page's answer.</returns>
    private static Task<TileListResult> Listed(LoaderHarness harness, bool draft) =>
        OnPage(harness, page => page.ListTiles(new DraftArguments { Draft = draft, ViewId = 0 }, CancellationToken.None));

    /// <summary>Loads the sales of tile 1 in Germany on the page.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="draft">Whether as in edit mode.</param>
    /// <returns>The number.</returns>
    private static async Task<decimal> Germany(LoaderHarness harness, bool draft)
    {
        var answer = await OnPage(harness, page => page.LoadTile(new LoadTileArguments
        {
            TileId = 1,
            Draft = draft,
            ViewId = 0,
            From = "2026-06-09",
            To = "2026-06-15",
            Filters = new() { [Country] = ["DE"] },
        }, CancellationToken.None));
        Assert.True(answer.Result is not null, answer.State + answer.Message);
        return JsonDocument.Parse(answer.Result!).RootElement.GetProperty("value").GetDecimal();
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

        Assert.Equal("Sale country", Assert.Single(page.Filters).DisplayName);
        Assert.Equal([true, true, false], page.Tiles.Select(tile => tile.Filters.Contains(Country)));
        Assert.Equal([5m, 2m], [await Number(harness, 1), await Number(harness, 2)]);
        Assert.Equal([2m, 1m], [await Number(harness, 1, germany), await Number(harness, 2, germany)]);

        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [Country, Product] };
        Assert.Equal([Country, Product], (await Open(harness)).Filters.Select(filter => filter.Identifier).Order());
    }

    // Bug: the panel ignores the order an editor or a definition put the filters in.
    [Theory]
    [InlineData(Country, Product)]
    [InlineData(Product, Country)]
    public async Task Filters_come_in_the_order_of_the_dashboards_list(params string[] filters)
    {
        using var harness = With([.. filters, Channel]);

        Assert.Equal([.. filters, Channel], (await Open(harness)).Filters.Select(filter => filter.Identifier));
    }

    // Bug: every site gets filters nobody chose, or a value sent for one that wasn't added narrows a tile.
    [Fact]
    public async Task A_filter_nobody_added_does_nothing()
    {
        using var harness = With([]);

        Assert.Empty((await Open(harness)).Filters);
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
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [Country, Product] };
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

    // Bugs: a chart item or a request sent by hand still filters a view by a filter it leaves out, that also reaches the other views, or a tile loses its fixed values.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_view_without_a_filter_shows_all_values_but_those_a_tile_fixes(bool byAnyItem)
    {
        using var harness = With(byAnyItem ? [] : [Country], rules: new() { [Country] = new(ViewFilterMode.Excluded, []) }, byAnyItem: byAnyItem);
        var tiles = await harness.Tiles.List(1, CancellationToken.None);
        string rule = FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(TileFilterMode.Fixed, ["DE"]) })!;
        await harness.Tiles.ReplaceTiles(1, [.. tiles.Select(saved => saved.Placement.TileId == 2 ? saved with { Filters = rule } : saved)], [.. harness.Tiles.Views[1]], CancellationToken.None);
        Dictionary<string, IReadOnlyList<string>> france = new() { [Country] = ["FR"] };

        Assert.Equal([5m, 1m], [await Number(harness, 1, france, viewId: 1), await Number(harness, 2, france, viewId: 1)]);
        Assert.Equal(1m, await Number(harness, 1, france));
    }

    // Bugs: the dashboard opens at All, nobody can choose anything else, or its values reach a view that has a rule of its own.
    [Theory]
    [InlineData(null, null, 2)]
    [InlineData(null, "FR", 1)]
    [InlineData(null, "", 5)]
    [InlineData(null, "gone", 0)]
    [InlineData("Open", null, 2)]
    [InlineData("Preset", null, 1)]
    [InlineData("Locked", "gone", 1)]
    [InlineData("All", null, 5)]
    [InlineData("All", "FR", 1)]
    [InlineData("Excluded", null, 5)]
    public async Task A_dashboard_opens_with_its_values_until_a_view_or_person_sets_others(string? view, string? chosen, int expected)
    {
        Dictionary<string, ViewFilterRule>? rules = view is null or "Open" ? null
            : new() { [Country] = new(Enum.Parse<ViewFilterMode>(view), view is "Preset" or "Locked" ? ["FR"] : []) };
        using var harness = With([Country], rules: rules);

        // A value nobody is offered anymore can still be chosen again, because the dashboard opens with it.
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { FilterValues = new Dictionary<string, IReadOnlyList<string>> { ["tests.country"] = chosen == "gone" ? ["gone"] : ["DE"] } };
        Dictionary<string, IReadOnlyList<string>> choice = chosen is null ? [] : new() { [Country] = chosen.Split(',', StringSplitOptions.RemoveEmptyEntries) };

        Assert.Equal(expected, await Number(harness, 1, choice, view is null ? null : 1));
    }

    // Bug: a tile that ignores the filter is narrowed, or the page keeps numbers from before the dashboard opened with other values.
    [Fact]
    public async Task Values_of_the_dashboard_leave_a_tile_with_its_own_rule_alone_and_reload_the_others()
    {
        using var harness = With([Country]);
        var tiles = await harness.Tiles.List(1, CancellationToken.None);
        string ignore = FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(TileFilterMode.Ignore, []) })!;
        await harness.Tiles.ReplaceTiles(1, [.. tiles.Select(saved => saved.Placement.TileId == 2 ? saved with { Filters = ignore } : saved)], [], CancellationToken.None);
        string before = (await Listed(harness, draft: false)).Tiles.Single(tile => tile.Id == 1).Version;

        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { FilterValues = new Dictionary<string, IReadOnlyList<string>> { [Country] = ["DE"] } };

        Assert.Equal([2m, 2m], [await Number(harness, 1), await Number(harness, 2)]);
        Assert.NotEqual(before, (await Listed(harness, draft: false)).Tiles.Single(tile => tile.Id == 1).Version);
    }

    // Bugs: values reach readers before Save, are lost when a filter is added from a tile, stay behind when their filter is removed, or a value that doesn't
    // exist is stored; or the panel doesn't show them.
    [Fact]
    public async Task An_editor_sets_the_values_a_dashboard_opens_with()
    {
        using var harness = With([Country]);

        Assert.NotNull(await Apply(harness, [Country], values: new() { [Country] = ["XX"] }));
        Assert.Null(await Apply(harness, [Country], values: new() { [Country] = ["FR", "DE"], [Product] = ["Tea"] }));

        Assert.Null(Assert.Single((await Listed(harness, draft: false)).Filters).Rule);
        var rule = Assert.Single((await Listed(harness, draft: true)).Filters).Rule!;
        Assert.Equal((false, true, "Germany|FR"), (rule.IsLocked, rule.IsOfDashboard, string.Join('|', rule.Values.Select(value => value.Label))));
        Assert.Null(await Apply(harness, [Country, Product]));
        Assert.Equal([Country], (await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Values.Keys);
        var choices = (await OnPage(harness, page => page.ListFilterValues(new FilterArguments { Filter = Country }, CancellationToken.None))).Filter!;
        Assert.Contains(choices.Options, option => option.Value == "FR");

        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Saved);
        Assert.Equal(["DE", "FR"], harness.Tiles.Dashboards[0].FindValues(Country)!);
        Assert.Null(await Apply(harness, [Product]));
        Assert.Empty((await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Values);
    }

    // Bug: applying the panel without a change starts unsaved changes, so an editor is warned about nothing.
    [Fact]
    public async Task Applying_the_same_values_changes_nothing()
    {
        using var harness = With([Country]);
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { FilterValues = new Dictionary<string, IReadOnlyList<string>> { [Country] = ["DE", "FR"] } };

        Assert.Null(await Apply(harness, [Country], values: new() { [Country] = ["FR", "DE"] }));

        Assert.Null((await Listed(harness, draft: true)).DraftSince);
    }

    // Bug: an email is filtered by what the dashboard opens with and doesn't say so.
    [Fact]
    public async Task An_email_names_the_values_the_dashboard_opens_with()
    {
        using var harness = With([Country]);
        harness.Sales.Sales = [.. Enumerable.Repeat(new Sale(new(2026, 6, 14), "Tea", Country: "DE"), 41), new(new(2026, 6, 14), "Tea", Country: "FR")];
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { FilterValues = new Dictionary<string, IReadOnlyList<string>> { [Country] = ["DE"] } };
        EmailReportTests.Subscribe(harness, 1, [SystemPermissions.VIEW, "Tests.Secret", "Tests.Returns"], filters: []);

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains("41", text, StringComparison.Ordinal);
        Assert.Contains("Sale country: Germany", text, StringComparison.Ordinal);
    }

    // Bugs: values set in code are lost on the way to the dashboard or back to code, one for a filter the dashboard doesn't have is stored, or replacing the
    // dashboard drops an editor's.
    [Fact]
    public async Task A_definition_and_an_assistant_can_set_the_values_a_dashboard_opens_with()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var provisioner = scope.ServiceProvider.GetRequiredService<DashboardProvisioner>();
        var assistant = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();
        static DashboardDefinition Define(params string[] filters) => new("Tests.Shop", "Shop", [])
        {
            Filters = filters,
            FilterValues = new Dictionary<string, IReadOnlyList<string>> { [Country] = ["FR", "DE"] },
        };

        Assert.Contains(Country, (await Assert.ThrowsAsync<ArgumentException>(() => provisioner.Ensure(Define(Channel), CancellationToken.None))).Message, StringComparison.Ordinal);
        await provisioner.Ensure(Define(Country), CancellationToken.None);
        Assert.Contains($"FilterValues = new Dictionary<string, IReadOnlyList<string>> {{ [\"{Country}\"] = [\"DE\", \"FR\"] }}", (await assistant.GetCode("Tests.Shop", CancellationToken.None))!.Code, StringComparison.Ordinal);

        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with
        {
            Filters = [Country, Channel],
            FilterValues = new Dictionary<string, IReadOnlyList<string>> { [Channel] = ["web"], [Country] = ["US"] },
        };
        var read = (await assistant.GetDashboard("Tests.Shop", CancellationToken.None))!;
        Assert.Null((await assistant.Save(read, replace: true, CancellationToken.None)).Problems);
        Assert.Equal(["US"], harness.Tiles.Dashboards[0].FindValues(Country)!);
        await provisioner.Replace(Define(Country), CancellationToken.None);
        Assert.Equal(["DE", "FR"], harness.Tiles.Dashboards[0].FindValues(Country)!);
        Assert.Equal(["web"], harness.Tiles.Dashboards[0].FindValues(Channel)!);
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
        harness.Tiles.Dashboards.Add(new(2, "Tests.Other", "Other", 30) { Filters = [Product] });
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

    // Bugs: taking a filter away silently opens a view or a tile that depends on it, or one that doesn't exist can be added by hand.
    [Theory]
    [InlineData(null, null, Country, null)]
    [InlineData(null, null, "", null)]
    [InlineData(null, null, "Tests.Country,Tests.Nothing", "Tests.Nothing")]
    [InlineData(null, null, "Tests.Country,Tests.Region", null)]
    [InlineData("Locked", null, "", "Team")]
    [InlineData("Preset", null, "", "Team")]
    [InlineData("Locked", null, Country, null)]
    [InlineData("Excluded", null, "", null)]
    [InlineData(null, "Fixed", "", "Tile 1")]
    [InlineData(null, "Ignore", "", null)]
    public async Task A_filter_that_is_in_use_can_not_be_taken_away(string? view, string? tile, string chosen, string? named)
    {
        using var harness = With([Country], rules: view is null ? null : new() { [Country] = new(Enum.Parse<ViewFilterMode>(view), ["DE"]) });
        var tiles = await harness.Tiles.List(1, CancellationToken.None);
        string? rule = tile is null ? null : FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(Enum.Parse<TileFilterMode>(tile), tile == "Fixed" ? ["DE"] : []) });
        await harness.Tiles.ReplaceTiles(1, [.. tiles.Select(saved => saved.Placement.TileId == 1 ? saved with { Title = "Tile 1", Filters = rule } : saved)], [.. harness.Tiles.Views[1]], CancellationToken.None);

        string? problem = await Apply(harness, chosen.Split(',', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(named is null, problem is null);
        Assert.Contains(named ?? string.Empty, problem ?? string.Empty, StringComparison.Ordinal);
    }

    // Bug: turning the switch off silently changes the numbers of a view that opens with a filter the dashboard doesn't have.
    [Theory]
    [InlineData("Preset", false, "", "Team")]
    [InlineData("Preset", false, Country, null)]
    [InlineData("Preset", true, "", null)]
    [InlineData("Locked", false, "", null)]
    public async Task Chart_items_can_not_stop_filtering_while_a_view_depends_on_it(string view, bool byAnyItem, string chosen, string? named)
    {
        using var harness = With([], rules: new() { [Country] = new(Enum.Parse<ViewFilterMode>(view), ["DE"]) }, byAnyItem: true);

        string? problem = await Apply(harness, chosen.Split(',', StringSplitOptions.RemoveEmptyEntries), byAnyItem);

        Assert.Equal(named is null, problem is null);
        Assert.Contains(named ?? string.Empty, problem ?? string.Empty, StringComparison.Ordinal);
    }

    // Bugs: an editor isn't told which tiles a filter changes, or that none does, can't tell two of one name apart, or is offered one of data they may not use.
    [Fact]
    public async Task An_editor_sees_which_tiles_each_filter_changes()
    {
        using var harness = With([Country, "Tests.Gone"]);
        var tile = (await harness.Tiles.Find(2, CancellationToken.None))!;
        await harness.Tiles.ReplaceTiles(1, [.. (await harness.Tiles.List(1, CancellationToken.None)).Select(saved => saved == tile
            ? tile with { Filters = FilterRules.Write(new Dictionary<string, TileFilterRule> { [Country] = new(TileFilterMode.Ignore, []) }) } : saved)], [], CancellationToken.None);

        var list = await OnPage(harness, page => page.ListFilters(CancellationToken.None));

        Assert.Equal([Country, "Tests.Gone"], list.Chosen);
        Assert.Equal(3, list.TileCount);
        Assert.Equal([1], list.Filters.Single(filter => filter.Identifier == Country).UsedBy.Select(used => used.Id));
        Assert.Equal([2], list.Filters.Single(filter => filter.Identifier == Product).UsedBy.Select(used => used.Id));
        Assert.Empty(list.Filters.Single(filter => filter.Identifier == "Tests.Region").UsedBy);
        Assert.Contains("removed", list.Filters.Single(filter => filter.Identifier == "Tests.Gone").DisplayName, StringComparison.Ordinal);
        Assert.Equal(list.Filters.Count, list.Filters.DistinctBy(filter => filter.DisplayName).Count());
        harness.Permissions.Denied.Add("Tests.Secret");
        Assert.DoesNotContain((await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Filters, filter => filter.Identifier == "Tests.Region");
    }

    // Bugs: a filter does nothing until it is saved, other people get it before, or saving or reverting leaves it out or behind.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_filter_added_in_edit_mode_works_there_and_reaches_the_others_with_Save(bool save)
    {
        using var harness = With([]);
        string version = (await Listed(harness, draft: false)).Tiles[0].Version;

        Assert.Null(await Apply(harness, [Country], byAnyItem: true));

        var edited = await Listed(harness, draft: true);
        Assert.Contains(edited.Filters, filter => filter is { Identifier: Country, ByItemOnly: false, Options.Count: > 0 });
        Assert.NotNull(edited.DraftSince);
        Assert.Equal(1, edited.FilterCount);

        // The page keeps what a tile shows while its version stays the same.
        Assert.NotEqual(version, edited.Tiles[0].Version);
        Assert.Empty((await Listed(harness, draft: false)).Filters);
        Assert.Equal([2m, 5m], [await Germany(harness, draft: true), await Germany(harness, draft: false)]);

        if (save)
        {
            Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Saved);
        }
        else
        {
            await OnPage(harness, page => page.DiscardDraft(CancellationToken.None));
        }

        Assert.Equal(save ? [Country] : [], harness.Tiles.Dashboards[0].Filters);
        Assert.Equal(save, harness.Tiles.Dashboards[0].FiltersByAnyItem);
        Assert.Equal(save ? 2m : 5m, await Germany(harness, draft: false));
        Assert.Equal(save ? [Country] : [], (await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Chosen);
    }

    // Bug: an editor who adds a tile and its filter gets no values to choose until both are saved.
    [Fact]
    public async Task A_filter_offers_the_values_of_a_tile_that_is_not_saved_yet()
    {
        using var harness = With([]);
        await harness.Tiles.ReplaceTiles(1, [], [], CancellationToken.None);
        Assert.NotNull((await OnPage(harness, page => page.AddTile(new AddTileArguments { Identifier = "Tests.Sales" }, CancellationToken.None))).Tile);

        Assert.Null(await Apply(harness, [Country]));

        Assert.Contains((await Listed(harness, draft: true)).Filters.Single(filter => filter.Identifier == Country).Options, option => option.Value == "DE");
    }

    // Bug: saving silently undoes the filters a colleague saved meanwhile.
    [Fact]
    public async Task Filters_a_colleague_saved_meanwhile_are_replaced_only_when_confirmed()
    {
        using var harness = With([]);
        await Apply(harness, [Country]);
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [Product] };

        var refused = await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None));

        Assert.Equal((false, true), (refused.Saved, refused.IsConflict));
        Assert.Equal([Product], harness.Tiles.Dashboards[0].Filters);
        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments { ReplaceOthers = true }, CancellationToken.None))).Saved);
        Assert.Equal([Country], harness.Tiles.Dashboards[0].Filters);
    }

    // Bugs: a filter is taken away from under a view the editor just changed, on Apply or, when the view changed afterwards, on Save; or a view as it was
    // saved keeps the editor from taking the filter away although they already changed it.
    [Fact]
    public async Task What_counts_for_taking_a_filter_away_is_the_view_as_it_is_being_edited()
    {
        using var harness = With([Country]);
        Task<SaveViewResult> Lock(params string[] values) => OnPage(harness, page => page.SaveView(new SaveViewArguments
        {
            ViewId = 1,
            Filters = values.Length == 0 ? [] : new() { [Country] = new ViewFilterArguments { Mode = "Locked", Values = [.. values] } },
        }, CancellationToken.None));

        Assert.Equal(1, (await Lock("DE")).ViewId);
        Assert.Contains("Team", await Apply(harness, []), StringComparison.Ordinal);
        await Lock();
        Assert.Null(await Apply(harness, []));

        await Lock("DE");
        var refused = await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None));
        Assert.Contains("Team", refused.Message, StringComparison.Ordinal);
        Assert.Equal([Country], harness.Tiles.Dashboards[0].Filters);

        await Lock();
        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Saved);
        Assert.Empty(harness.Tiles.Dashboards[0].Filters);
    }

    // Bug: a direct call changes the filters, or lists those of data nobody shared, without the permission to edit.
    [Fact]
    public async Task Without_the_permission_to_edit_nobody_changes_the_filters()
    {
        using var harness = With([Country]);
        harness.Permissions.Denied.Add(SystemPermissions.UPDATE);

        Assert.NotNull(await Apply(harness, []));
        Assert.Empty((await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Filters);
        Assert.Empty((await OnPage(harness, page => page.ListViewFilters(new ViewArguments { ViewId = 1 }, CancellationToken.None))).Filters);
        Assert.Equal(0, (await Listed(harness, draft: true)).FilterCount);

        harness.Permissions.Denied.Remove(SystemPermissions.UPDATE);
        Assert.Equal([Country], (await OnPage(harness, page => page.ListFilters(CancellationToken.None))).Chosen);
    }

    // Bug: changes begun before an update empty the dashboard's filters, or can't be saved because the filters seem to be somebody else's change.
    [Fact]
    public async Task Changes_of_an_earlier_version_keep_the_saved_filters()
    {
        using var harness = With([Country], byAnyItem: true);
        var saved = await harness.Tiles.List(1, CancellationToken.None);
        await harness.Services.GetRequiredService<IDraftStore>().Save(1, harness.SignedIn.UserId, new StoredDraft(saved, [.. saved.Select(tile => tile with { Title = "Renamed" })], DateTime.Now)
        {
            OriginalViews = harness.Tiles.Views[1],
            Views = harness.Tiles.Views[1],
        }, CancellationToken.None);

        Assert.Contains((await Listed(harness, draft: true)).Filters, filter => filter is { Identifier: Country, ByItemOnly: false });
        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Saved);

        Assert.Equal([Country], harness.Tiles.Dashboards[0].Filters);
        Assert.True(harness.Tiles.Dashboards[0].FiltersByAnyItem);
        Assert.All(await harness.Tiles.List(1, CancellationToken.None), tile => Assert.Equal("Renamed", tile.Title));
    }

    // Bugs: a new dashboard shows filters nobody chose, doesn't react to a chart item, or reads the choices of every filter each time it opens.
    [Fact]
    public async Task On_a_new_dashboard_only_chart_items_filter()
    {
        using var harness = With([], SalesByCountry, byAnyItem: true);
        int loads = harness.Sales.Loads;

        var filters = (await Open(harness)).Filters;

        Assert.All(filters, filter => Assert.True(filter.ByItemOnly && filter.Options.Count == 0));
        Assert.Contains(filters, filter => filter.Identifier == Country);
        Assert.Equal(loads, harness.Sales.Loads);
        Assert.Equal(Country, Assert.IsType<BreakdownResult>((await harness.Load()).Result).Filter);
        Assert.Equal([2m, 1m], [await Number(harness, 2), await Number(harness, 2, new() { [Country] = ["DE"] })]);
    }

    // Bug: a view's lock silently stops working because the dashboard doesn't have the filter, so a team sees everybody's numbers.
    [Fact]
    public async Task A_view_locks_a_filter_the_dashboard_does_not_have()
    {
        using var harness = With([], rules: new() { [Country] = new(ViewFilterMode.Locked, ["DE"]) });

        Assert.Equal(2m, await Number(harness, 1, viewId: 1));
        Assert.True(Assert.Single((await Open(harness, viewId: 1)).Filters).Rule!.IsLocked);
    }

    // Bug: a filter that was added before its tile is shown to readers without anything to filter, or isn't once there is a tile.
    [Fact]
    public async Task A_filter_no_tile_uses_is_shown_once_a_tile_does()
    {
        using var harness = With(["Tests.Region"]);
        Assert.Empty((await Open(harness)).Filters);

        harness.Tiles.AddSource(9, """{"kind":"Number","measures":["Sales"]}""", "Tests.Particular");

        Assert.Equal("Tests.Region", Assert.Single((await Open(harness)).Filters).Identifier);
    }

    // Bugs: after the update a dashboard misses a filter it had, shows one it hid, starts to react to chart items of a hidden filter, or a second start
    // overwrites what an editor chose since.
    [Fact]
    public async Task Dashboards_of_earlier_versions_keep_their_filters()
    {
        using var harness = With([], byAnyItem: true);
        harness.Tiles.AddSource(4, """{"kind":"Number","measures":["Sales"]}""", "Tests.Particular");
        harness.Tiles.WithoutFilterList[1] = (["tests.region"], [Country]);
        using var scope = harness.Services.CreateScope();
        var conversion = scope.ServiceProvider.GetRequiredService<FilterListConversion>();

        await conversion.Run(CancellationToken.None);

        Assert.Equal([Channel, Country], harness.Tiles.Dashboards[0].Filters.Order());
        Assert.False(harness.Tiles.Dashboards[0].FiltersByAnyItem);
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [Product] };
        await conversion.Run(CancellationToken.None);
        Assert.Equal([Product], harness.Tiles.Dashboards[0].Filters);
    }

    // Bug: one dashboard that can't be converted leaves all others without filters, or keeps the site from starting.
    [Fact]
    public async Task A_dashboard_that_can_not_be_converted_does_not_stop_the_others()
    {
        using var harness = With([]);
        harness.Tiles.WithoutFilterList[99] = ([], []);
        harness.Tiles.WithoutFilterList[1] = ([], [Country]);
        using var scope = harness.Services.CreateScope();

        await scope.ServiceProvider.GetRequiredService<FilterListConversion>().Run(CancellationToken.None);

        Assert.Equal([Channel, Country], harness.Tiles.Dashboards[0].Filters.Order());
    }

    // Bugs: a dashboard in code can't have filters or loses them on the way to code, a tile rule needs its filter on the dashboard, one that doesn't exist is
    // stored, or replacing a dashboard drops the filter an editor's view depends on or changes what chart items do.
    [Fact]
    public async Task A_definition_can_add_filters_and_keeps_those_of_editors()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var provisioner = scope.ServiceProvider.GetRequiredService<DashboardProvisioner>();
        static DashboardDefinition Define(params string[] filters) => new("Tests.Shop", "Shop",
            [new("Tests.Sales", "Sales", 0, 0, 4, 3) { View = ReportView.Number("Sales"), Filters = new Dictionary<string, TileFilter> { [Country] = TileFilter.Fixed("DE") } }])
        {
            Filters = filters,
            FilterByAnyItem = false,
        };

        Assert.Contains("Tests.Nothing", (await Assert.ThrowsAsync<ArgumentException>(() => provisioner.Ensure(Define(Country, "Tests.Nothing"), CancellationToken.None))).Message, StringComparison.Ordinal);
        await provisioner.Ensure(Define(Country, Channel), CancellationToken.None);
        var code = await scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>().GetCode("Tests.Shop", CancellationToken.None);

        Assert.Null(code!.Problems);
        Assert.Contains($"Filters = [\"{Country}\", \"{Channel}\"]", code.Code, StringComparison.Ordinal);
        Assert.Contains("FilterByAnyItem = false", code.Code, StringComparison.Ordinal);
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [Country, Product], FiltersByAnyItem = true };
        await provisioner.Replace(Define(Country), CancellationToken.None);
        Assert.Equal([Country, Product], harness.Tiles.Dashboards[0].Filters);
        Assert.True(harness.Tiles.Dashboards[0].FiltersByAnyItem);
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
        Assert.Equal([Country], harness.Tiles.Dashboards[0].Filters);
        Assert.Equal(["DE"], Assert.Single(await harness.Tiles.List(1, CancellationToken.None)).FindFilter(Country)!.Values);
    }
}
