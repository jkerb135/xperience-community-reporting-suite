using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Tiles of a source that loads rows and leaves narrowing, grouping and computing to the library.</summary>
public class RowReportDataSourceTests
{
    /// <summary>A Wednesday, so its week starts before the range.</summary>
    private static readonly DateOnly wednesday = new(2026, 6, 3);

    // Bug: a tile over rows and a tile over SQL disagree on the same data, because of week starts, the case of texts, missing values or averages.
    [Theory]
    [InlineData("""{"kind":"Number","measures":["Buyers"]}""", "3")]
    [InlineData("""{"kind":"Number","measures":["PerBuyer"]}""", "1.25")]
    [InlineData("""{"kind":"Bar","measures":["Sales"],"groupBy":["Product"]}""", "Coffee=2|Tea=2|(none)=1")]
    [InlineData("""{"kind":"Bar","measures":["Revenue"],"groupBy":["Product"]}""", "Coffee=30|Tea=12|(none)=0")]
    [InlineData("""{"kind":"Bar","measures":["Average"],"groupBy":["Product"]}""", "Coffee=15|Tea=6")]
    [InlineData("""{"kind":"Bar","measures":["Sales"],"groupBy":["Channel"]}""", "Website=3 (web)|shop=1 (shop)|(none)=1")]
    [InlineData("""{"kind":"Column","measures":["Sales"],"groupBy":["Channel"]}""", "Website=3 (web)|shop=1 (shop)|(none)=1")]
    [InlineData("""{"kind":"Column","measures":["Sales"],"groupBy":["Product"],"splitBy":"Channel"}""",
        "Coffee: Website=2 (none)= shop=|Tea: Website=1 (none)= shop=1|(none): Website= (none)=1 shop= / Website (web)|(none)|shop (shop)")]
    [InlineData("""{"kind":"Bar","measures":["Buyers"],"groupBy":["Channel"],"splitBy":"Country"}""", "Website (web): (none)=1 Germany=1|(none): (none)=1 Germany=|shop (shop): (none)=1 Germany= / (none)|Germany")]
    [InlineData("""{"kind":"Map","measures":["Sales"],"groupBy":["Country"]}""", "Germany=2 [DE]|No country=3")]
    [InlineData("""{"kind":"Line","measures":["Sales"],"grain":"Week"}""", "Sales: 06-01=2 06-08=2 06-15=1")]
    [InlineData("""{"kind":"Line","measures":["Buyers"],"splitBy":"Product","grain":"Week"}""", "(none): 06-01=0 06-08=1 06-15=0|Coffee: 06-01=1 06-08=0 06-15=0|Tea: 06-01=0 06-08=1 06-15=1")]
    [InlineData("""{"kind":"Table","measures":["Sales","Average"],"groupBy":["Product","At"],"grain":"Month","sortBy":"Product","sortDescending":false}""",
        "(none),2026-06-01,1,|Coffee,2026-06-01,2,15|Tea,2026-06-01,2,6")]
    [InlineData("""{"kind":"Rows","sortBy":"Amount","sortDescending":true,"topN":2}""", "ANN,20|ann,10")]
    public async Task Rows_are_grouped_and_computed_as_an_SQL_source_does(string view, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Filters = ["Tests.Channel"], FiltersByAnyItem = false });
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        harness.Sales.Sales =
        [
            new(new(2026, 6, 3), "Coffee", 10, "ann", "web", "DE"),

            // A Sunday belongs to the week that started on Monday June 1.
            new(new(2026, 6, 7), "coffee", 20, "ANN", "web", "DE"),
            new(new(2026, 6, 8), "Tea", 5, "bob", "shop"),
            new(new(2026, 6, 14, 23, 59, 0), null, null, "cid"),
            new(new(2026, 6, 15), "Tea", 7, "bob", "web"),
        ];

        var outcome = await harness.Load(from: wednesday);

        Assert.Equal(expected, Text(outcome.Result));
    }

    // Bugs: a line of different buyers leaves out the days without any, or a line of averages drops to 0 on them.
    [Theory]
    [InlineData("Buyers", "Buyers: 06-03=2 06-04=0 06-05=1")]
    [InlineData("Average", "Average sale: 06-03=15 06-05=6")]
    public async Task An_empty_day_is_zero_for_a_distinct_count_and_a_gap_for_an_average(string measure, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Line","measures":["{{measure}}"]}""", "Tests.Sales");
        harness.Sales.Sales = [new(new(2026, 6, 3), null, 10, "ann"), new(new(2026, 6, 3), null, 20, "bob"), new(new(2026, 6, 5), null, 6, "ann")];

        var outcome = await harness.Load(from: wednesday, to: wednesday.AddDays(2));

        Assert.Equal(expected, Text(outcome.Result));
    }

    // Bugs: months are sorted by value, or by their name across a year; a month without sales is missing or an average of nothing reads as 0;
    // top N cuts months off; or the table and the CSV file show other values than the chart.
    [Theory]
    [InlineData("Bar", "Sales", "2025-11-01=1|2025-12-01=3|2026-01-01=0|2026-02-01=2")]
    [InlineData("Column", "Sales", "2025-11-01=1|2025-12-01=3|2026-01-01=0|2026-02-01=2")]
    [InlineData("Column", "Average", "2025-11-01=5|2025-12-01=20|2026-02-01=8")]
    public async Task Bars_and_columns_by_month_are_in_date_order_with_empty_months_shown(string kind, string measure, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"{{kind}}","measures":["{{measure}}"],"groupBy":["At"],"grain":"Month","topN":1,"other":true}""", "Tests.Sales");
        harness.Sales.Sales =
        [
            new(new(2025, 12, 31), null, 10), new(new(2025, 12, 1), null, 20), new(new(2025, 12, 2), null, 30),
            new(new(2026, 2, 1), null, 6), new(new(2026, 2, 28), null, 10), new(new(2025, 11, 30), null, 5),
        ];

        var outcome = await harness.Load(from: new(2025, 11, 15), to: new(2026, 2, 28));

        var result = Assert.IsType<BreakdownResult>(outcome.Result);
        Assert.Equal(expected, Text(result));
        Assert.Equal((Enum.Parse<BreakdownDisplay>(kind), ReportGrain.Month), (result.Display, result.Grain));
        var tile = Assert.Single(await harness.Tiles.List(1, CancellationToken.None));
        var table = ResultTables.From(tile, result, harness.Registry.FindFor(tile)!)!;
        Assert.Equal(expected, string.Join("|", table.Rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row[0]:yyyy-MM-dd}={row[1]}"))));
    }

    // Bugs: the parts of a stack add up to less than its total or than the same chart without a split, because "Other" lost what is outside both the
    // largest groups and the largest parts, or the groups kept are the largest of one part.
    [Theory]
    [InlineData("Sales", "Product")]
    [InlineData("Revenue", "Product")]
    [InlineData("Revenue", "At")]
    public async Task The_parts_add_up_to_the_same_chart_without_a_split(string measure, string groupBy)
    {
        using var harness = new LoaderHarness();
        string view = $$"""{"kind":"Column","measures":["{{measure}}"],"groupBy":["{{groupBy}}"],"topN":5,"other":true}""";
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        harness.Tiles.AddSource(2, view.Replace("\"topN\"", "\"splitBy\":\"Country\",\"arrangement\":\"Stacked\",\"topN\"", StringComparison.Ordinal), "Tests.Sales");
        harness.Sales.Sales = [.. from product in Enumerable.Range(1, 8) from country in Enumerable.Range(1, 9) from sale in Enumerable.Range(0, product * country % 5)
            select new Sale(new(2026, 6, 3 + (product * sale % 7)), $"P{product}", product * country, Country: $"C{country}")];

        var whole = Assert.IsType<BreakdownResult>((await harness.Load(1, from: wednesday)).Result);
        var split = Assert.IsType<GroupedResult>((await harness.Load(2, from: wednesday)).Result);

        Assert.Equal(6, split.Parts.Count);
        Assert.Equal(whole.Rows.Select(row => (row.Label, row.Day, row.IsOther, row.Value)),
            split.Categories.Select((category, index) => (category.Label, category.Day, category.IsOther, split.Parts.Sum(part => part.Values[index] ?? 0))));
    }

    // Bug: unique buyers are ranked by adding up the cells, so someone who bought everywhere counts once per cell and a small group or part is kept.
    [Theory]
    [InlineData("Product", "Country")]
    [InlineData("Country", "Product")]
    public async Task Groups_and_parts_of_a_unique_count_are_ranked_by_the_whole_range(string groupBy, string splitBy)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Column","measures":["Buyers"],"groupBy":["{{groupBy}}"],"splitBy":"{{splitBy}}","topN":5,"other":true}""", "Tests.Sales");

        // Product P0 has one buyer in every country; each other product has two buyers in one country.
        harness.Sales.Sales =
        [
            .. Enumerable.Range(1, 5).Select(index => new Sale(new(2026, 6, 4), "P0", Buyer: "same", Country: $"C{index}")),
            .. Enumerable.Range(1, 5).SelectMany(index => new[] { "x", "y" }.Select(buyer => new Sale(new(2026, 6, 4), $"P{index}", Buyer: $"{buyer}{index}", Country: $"C{index}"))),
        ];

        var result = Assert.IsType<GroupedResult>((await harness.Load(from: wednesday)).Result);

        var products = groupBy == "Product" ? result.Categories.Select(category => category.Label) : result.Parts.Select(part => part.Name);
        Assert.Equal(["P1", "P2", "P3", "P4", "P5"], products.Order());
    }

    // Bugs: an average that is missing in a month reads as 0, a month moves to another place, or the table and CSV show other values than the chart.
    [Theory]
    [InlineData("Sales", "2025-12-01: Tea=2 Coffee=0|2026-01-01: Tea=0 Coffee=0|2026-02-01: Tea=0 Coffee=1")]
    [InlineData("Average", "2025-12-01: Tea=15 Coffee=|2026-02-01: Tea= Coffee=5")]
    public async Task Split_months_are_in_date_order_and_a_table_shows_the_same_values(string measure, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Column","measures":["{{measure}}"],"groupBy":["At"],"splitBy":"Product","grain":"Month"}""", "Tests.Sales");
        harness.Sales.Sales = [new(new(2026, 2, 3), "Coffee", 5), new(new(2025, 12, 1), "Tea", 10), new(new(2025, 12, 31), "Tea", 20)];

        var result = Assert.IsType<GroupedResult>((await harness.Load(from: new(2025, 12, 1), to: new(2026, 2, 28))).Result);

        var tile = Assert.Single(await harness.Tiles.List(1, CancellationToken.None));
        var table = ResultTables.From(tile, result, harness.Registry.FindFor(tile)!)!;
        Assert.Equal(expected, string.Join("|", result.Categories.Select((category, index) => $"{category.Day:yyyy-MM-dd}: {Cells(result, index)}")));
        Assert.Equal(expected, string.Join("|", table.Rows.Select(row => string.Create(CultureInfo.InvariantCulture,
            $"{row[0]:yyyy-MM-dd}: {string.Join(" ", row.Skip(1).Select((cell, part) => string.Create(CultureInfo.InvariantCulture, $"{table.Columns[part + 1].Header}={cell}")))}"))));
    }

    // Bugs: refunds below 0 draw shares over 100%, the tile fails with an error the marketer can't act on, or an assistant is told that there is no data.
    [Theory]
    [InlineData("Stacked100", false)]
    [InlineData("Stacked", true)]
    public async Task Values_below_0_can_be_stacked_but_have_no_shares(string arrangement, bool draws)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Column","measures":["Revenue"],"groupBy":["Product"],"splitBy":"Country","arrangement":"{{arrangement}}"}""", "Tests.Sales");
        harness.Sales.Sales = [new(new(2026, 6, 4), "Tea", 10, Country: "DE"), new(new(2026, 6, 4), "Tea", -3, Country: "US")];

        var outcome = await harness.Load(from: wednesday);

        Assert.Equal(TileState.Loaded, outcome.State);
        Assert.Equal(draws, outcome.Result is GroupedResult);
        if (!draws)
        {
            Assert.NotEqual(ReportViews.NoDataMessage, Assert.IsType<EmptyReportResult>(outcome.Result).ForAssistants);
        }
    }

    // Bug: a chart of more periods than fit is cut off and reads as complete, or an assistant is told that there is no data.
    [Theory]
    [InlineData(50, "Day", true)]
    [InlineData(51, "Day", false)]
    [InlineData(51, "Week", true)]
    public async Task More_periods_than_fit_give_a_message_instead_of_a_cut_chart(int days, string grain, bool fits)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Column","measures":["Sales"],"groupBy":["At"],"grain":"{{grain}}"}""", "Tests.Sales");
        harness.Sales.Sales = [new(LoaderHarness.Today.ToDateTime(TimeOnly.MinValue), null, 10)];

        var result = (await harness.Load(from: LoaderHarness.Today.AddDays(1 - days))).Result;

        Assert.Equal(fits, result is BreakdownResult);
        if (!fits)
        {
            var message = Assert.IsType<EmptyReportResult>(result);
            Assert.Contains("51", message.Message, StringComparison.Ordinal);
            Assert.False(message.DependsOnRange);
            Assert.NotEqual(ReportViews.NoDataMessage, message.ForAssistants);
        }
    }

    // Bug: rows that Load returned without narrowing are counted, so the tile ignores the range or a filter that it says it follows.
    [Theory]
    [InlineData(new string[0], "In range, web|In range, shop|Last minute|In range, no channel")]
    [InlineData(new[] { "web" }, "In range, web|Last minute")]
    [InlineData(new[] { "web", "shop" }, "In range, web|In range, shop|Last minute")]
    public async Task Rows_outside_the_range_or_the_chosen_filter_values_are_left_out(string[] channels, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, """{"kind":"Rows"}""", "Tests.Sales");
        var today = LoaderHarness.Today.ToDateTime(TimeOnly.MinValue);
        harness.Sales.Sales =
        [
            new(today.AddDays(-7), null, Buyer: "Day before", Channel: "web"),
            new(today.AddDays(-6), null, Buyer: "In range, web", Channel: "WEB"),
            new(today, null, Buyer: "In range, shop", Channel: "shop"),
            new(today.AddDays(1).AddSeconds(-1), null, Buyer: "Last minute", Channel: "web"),
            new(today.AddDays(1), null, Buyer: "Tomorrow", Channel: "web"),
            new(null, null, Buyer: "No date", Channel: "web"),
            new(today, null, Buyer: "In range, no channel"),
        ];

        var outcome = await harness.Load(filters: channels.Length == 0 ? null : new() { ["Tests.Channel"] = channels });

        var table = Assert.IsType<TableResult>(outcome.Result);
        Assert.Equal(expected, string.Join("|", table.Rows.Select(row => row[0])));
    }

    // Bug: rows cut off at the limit give a total that looks right, also when most of the loaded rows are outside the range.
    [Theory]
    [InlineData(50_000, "Loaded")]
    [InlineData(50_001, "Error")]
    public async Task More_rows_than_the_limit_are_an_error_not_a_partial_total(int rows, string state)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Sales"]}""", "Tests.Sales");
        var today = LoaderHarness.Today.ToDateTime(TimeOnly.MinValue);
        harness.Sales.Sales = [new(today, null), .. Enumerable.Repeat(new Sale(today.AddYears(-1), null), rows - 1)];

        var outcome = await harness.Load();

        Assert.Equal(Enum.Parse<TileState>(state), outcome.State);
        Assert.Equal(state == "Error", harness.Logger.Entries.Any(entry => entry.Level == LogLevel.Error && entry.Exception?.Message.Contains("50000", StringComparison.Ordinal) == true));
    }

    // Bugs: a donut's slices and total come from two calls to a paid API; a comparison reuses the current period's rows.
    [Theory]
    [InlineData("""{"kind":"Donut","measures":["Sales"],"groupBy":["Product"],"topN":5}""", 1, "P0=1|P1=1|P2=1|P3=1|P4=1 of 6")]
    [InlineData("""{"kind":"Number","measures":["Sales"],"compare":true}""", 2, "6 before 1")]
    public async Task Rows_load_once_per_period_however_often_a_view_asks(string view, int loads, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        var today = LoaderHarness.Today.ToDateTime(TimeOnly.MinValue);
        harness.Sales.Sales = [.. Enumerable.Range(0, 6).Select(index => new Sale(today, $"P{index}")), new(today.AddDays(-10), "Old")];

        var outcome = await harness.Load();

        Assert.Equal(expected, Text(outcome.Result));
        Assert.Equal(loads, harness.Sales.Loads);
    }

    // Bug: a row with several of a filter's values is lost unless its first one is chosen, or the rule runs at "All" and leaves nothing.
    [Theory]
    [InlineData(new string[0], "ann|bob|cid")]
    [InlineData(new[] { "us" }, "ann|bob")]
    [InlineData(new[] { "eu", "us" }, "ann|bob")]
    public async Task A_sources_own_filter_rule_gets_every_chosen_value_and_does_not_run_at_All(string[] regions, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, """{"kind":"Rows"}""", "Tests.Articles", """{"onlyAuthors":true}""");
        harness.Articles.Articles = [new(1, "ann", "eu", "us"), new(2, "bob", "us"), new(3, "cid")];

        var outcome = await harness.Load(filters: regions.Length == 0 ? null : new() { ["Tests.Region"] = regions });

        Assert.Equal(expected, Text(outcome.Result));
    }

    // Bug: two forms with the same name become one bar.
    [Fact]
    public async Task Labels_show_and_values_that_share_one_stay_apart()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Bar","measures":["Articles"],"groupBy":["Article"]}""", "Tests.Articles");
        harness.Articles.Articles = [new(1, "ann"), new(1, "bob"), new(2, "cid")];

        Assert.Equal("News=2|News=1", Text((await harness.Load()).Result));
    }

    // Bug: a source that sets its own limit still gets the default one.
    [Theory]
    [InlineData(3, "Loaded")]
    [InlineData(4, "Error")]
    public async Task A_source_can_set_its_own_row_limit(int rows, string state)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Articles"]}""", "Tests.Articles");
        harness.Articles.Articles = [.. Enumerable.Range(1, rows).Select(id => new Article(id, "ann"))];

        Assert.Equal(Enum.Parse<TileState>(state), (await harness.Load()).State);
    }

    // Bug: with a column left out, the values of another one show under its neighbor's header.
    [Theory]
    [InlineData(false, "ID,Author", "7,ann")]
    [InlineData(true, "Author", "ann")]
    public async Task A_source_can_offer_fewer_columns_for_its_settings_and_each_keeps_its_values(bool onlyAuthors, string headers, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, """{"kind":"Rows"}""", "Tests.Articles", onlyAuthors ? """{"onlyAuthors":true}""" : null);
        harness.Articles.Articles = [new(7, "ann")];

        var table = Assert.IsType<TableResult>((await harness.Load()).Result);

        Assert.Equal(headers, string.Join(",", table.Columns.Select(column => column.Header)));
        Assert.Equal(expected, Text(table));
    }

    // Bugs: a custom widget and a data source tile show different numbers for the same rows, range and filter values; a widget's weekly points are drawn as days.
    [Theory]
    [InlineData("""{"kind":"Number","measures":["Sales"],"compare":true}""")]
    [InlineData("""{"kind":"Line","measures":["Sales","Average"],"grain":"Week"}""")]
    [InlineData("""{"kind":"Line","measures":["Buyers"],"splitBy":"Channel","grain":"Week"}""")]
    [InlineData("""{"kind":"Bar","measures":["Revenue"],"groupBy":["Product"],"topN":5,"other":true}""")]
    [InlineData("""{"kind":"Donut","measures":["Sales"],"groupBy":["Product"],"topN":5}""")]
    [InlineData("""{"kind":"Map","measures":["Sales"],"groupBy":["Country"]}""")]
    [InlineData("""{"kind":"Table","measures":["Sales"],"groupBy":["Product","At"],"grain":"Month"}""")]
    [InlineData("""{"kind":"Rows","sortBy":"Amount"}""")]
    public async Task A_widget_that_shapes_its_rows_gives_the_same_result_as_a_source_with_those_rows(string view)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Filters = ["Tests.Channel"], FiltersByAnyItem = false });
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        var today = LoaderHarness.Today.ToDateTime(TimeOnly.MinValue);
        harness.Sales.Sales =
        [
            .. Enumerable.Range(0, 7).Select(index => new Sale(today.AddDays(-index), $"P{index}", index, $"buyer {index}", "web", "DE")),
            new(today, "p1", 10, "ann", "shop"),
            new(today, "Hidden", 99, "ann", "phone"),
            new(today.AddDays(-9), "P1", 5, "ann", "web"),
            new(null, "No date", 7, "ann", "web"),
        ];
        Dictionary<string, IReadOnlyList<string>> filters = new() { ["Tests.Channel"] = ["web", "shop"] };

        var tile = await harness.Load(filters: filters, applications: RecordsTests.Allowed);
        Assert.True(ReportViews.TryRead(view, out var read));
        var widget = ReportData.From(harness.Sales.Sales, new SalesSource(harness.Sales).Describe)
            .Show(new ReportView(read!), new ReportContext(LoaderHarness.Today.AddDays(-6), LoaderHarness.Today, filters, customerDataPlatform: false));

        Assert.Equal(TileState.Loaded, tile.State);
        Assert.IsNotType<EmptyReportResult>(widget);
        Assert.Equal(read!.Grain, widget is SeriesResult lines ? lines.Grain : read.Grain);
        Assert.Equal(JsonSerializer.Serialize(tile.Result), JsonSerializer.Serialize(widget));
    }

    /// <summary>Writes the parts of one category.</summary>
    /// <param name="result">The result.</param>
    /// <param name="category">The category's place.</param>
    /// <returns>Each part's name and value; no value where it has none.</returns>
    private static string Cells(GroupedResult result, int category) =>
        string.Join(" ", result.Parts.Select(part => string.Create(CultureInfo.InvariantCulture, $"{part.Name}={part.Values[category]}")));

    /// <summary>Writes a result on one line.</summary>
    /// <param name="result">The result.</param>
    /// <returns>Its values, with what a click or a map reads in brackets.</returns>
    private static string Text(ReportResult? result) => result switch
    {
        KpiResult number => string.Create(CultureInfo.InvariantCulture, $"{number.Value}{(number.PreviousValue is { } before ? $" before {before}" : string.Empty)}"),
        BreakdownResult breakdown => string.Join("|", breakdown.Rows.Select(row => string.Create(CultureInfo.InvariantCulture,
            $"{row.Label}={row.Value}{(row.FilterValue is null ? string.Empty : $" ({row.FilterValue})")}{(row.CountryCode is null ? string.Empty : $" [{row.CountryCode}]")}")))
            + (breakdown.Total is { } total ? string.Create(CultureInfo.InvariantCulture, $" of {total}") : string.Empty),

        GroupedResult grouped => string.Join("|", grouped.Categories.Select((category, index) => $"{category.Label}{(category.FilterValue is null ? string.Empty : $" ({category.FilterValue})")}: {Cells(grouped, index)}"))
            + " / " + string.Join("|", grouped.Parts.Select(part => part.Name + (part.FilterValue is null ? string.Empty : $" ({part.FilterValue})"))),

        // Lines of equal rank may come in any order.
        SeriesResult series => string.Join("|", series.Series.Select(line => $"{line.Name}: {string.Join(" ", line.Points.Select(point => string.Create(CultureInfo.InvariantCulture, $"{point.Day:MM-dd}={point.Value}")))}")
            .Order(StringComparer.Ordinal)),
        TableResult table => string.Join("|", table.Rows.Select(row => string.Join(",", row.Select(cell => cell is DateOnly day ? $"{day:yyyy-MM-dd}" : Convert.ToString(cell, CultureInfo.InvariantCulture))))),
        _ => result?.ToString() ?? "nothing",
    };
}
