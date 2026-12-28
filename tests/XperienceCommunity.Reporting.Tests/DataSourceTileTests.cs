using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Loading data source tiles: views checked on load, answers checked against the request, folding into "Other" and the contact model.</summary>
public class DataSourceTileTests
{
    private static readonly DateOnly monday = new(2026, 6, 8);

    [Theory]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"renamedAway":1}""", true, "Loaded")]
    [InlineData("""{"kind":"Bar","measures":["Removed"],"groupBy":["Country"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Removed"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Number","measures":["Count","Unique"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"topN":3}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Sparkle","measures":["Count"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":""", true, "NeedsConfiguration")]
    [InlineData(null, true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Removed"],"groupBy":["Country"]}""", false, "NeedsConfiguration")]
    [InlineData("""{"kind":"Map","measures":["Count"],"groupBy":["Country"]}""", true, "Loaded")]
    [InlineData("""{"kind":"Map","measures":["Count"],"groupBy":["Channel"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Number","measures":[]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country","Channel"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Donut","measures":["Count","Unique"],"groupBy":["Country"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Day"]}""", true, "Loaded")]
    [InlineData("""{"kind":"Line","measures":["Count","Unique"],"splitBy":"Country"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Line","measures":["Count","Unique"]}""", true, "Loaded")]
    [InlineData("""{"kind":"Line","measures":["Count","Amount"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Line","measures":["Count"],"splitBy":"Day"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Line","measures":["Count","Unique","Count","Unique","Count","Unique","Count"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"splitBy":"Country"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"splitBy":"Day"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Column","measures":["Count"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked"}""", true, "Loaded")]
    [InlineData("""{"kind":"Column","measures":["Unique"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Column","measures":["Count"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked100"}""", true, "Loaded")]
    [InlineData("""{"kind":"Column","measures":["Unique"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked100"}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Column","measures":["Unique"],"groupBy":["Country"],"splitBy":"Channel"}""", true, "Loaded")]
    [InlineData("""{"kind":"Table","measures":[],"groupBy":["Country"]}""", true, "NeedsConfiguration")]
    [InlineData("""{"kind":"Table","measures":["Count"]}""", true, "Loaded")]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Day","Country"]}""", true, "Loaded")]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Day","Country","Channel"]}""", true, "NeedsConfiguration")]
    public async Task A_view_that_no_longer_fits_its_source_asks_for_configuration_without_querying(string? view, bool canUpdate, string state)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, view);

        var outcome = await harness.Load(canUpdate: canUpdate);

        Assert.Equal(Enum.Parse<TileState>(state), outcome.State);
        Assert.Equal(outcome.State == TileState.Loaded ? 1 : 0, harness.Source.Queries.Count);
    }

    // Bug: a view is offered that the source has no field for, so the marketer can never finish the tile's settings.
    [Theory]
    [InlineData("", "Number|Table")]
    [InlineData("day", "Number|Line|Bar|Column|Donut|Table")]
    [InlineData("channel", "Number|Bar|Column|Donut|Table")]
    [InlineData("country", "Number|Bar|Column|Donut|Map|Table")]
    public void Only_views_the_source_has_the_fields_for_are_offered(string field, string expected)
    {
        var source = new ReportDataSourceBuilder().Measure("Count", "Contacts", ReportFormat.Number);
        switch (field)
        {
            case "day":
                source.TimeDimension("Day", "Day");
                break;
            case "channel":
                source.Dimension("Channel", "Channel");
                break;
            case "country":
                source.Dimension("Country", "Country");
                source.MapLastDimension("CountryCode");
                break;
            default:
                break;
        }

        Assert.Equal(expected, string.Join("|", ReportViews.Offered(source.Build([]))));
    }

    // Bug: applying a tile's settings without changing anything alters its view.
    [Theory]
    [InlineData("""{"kind":"Number","measures":["Count"],"compare":true}""")]
    [InlineData("""{"kind":"Number","measures":["Count"],"compare":"LastYear"}""")]
    [InlineData("""{"kind":"Line","measures":["Count","Unique"],"grain":"Week"}""")]
    [InlineData("""{"kind":"Line","measures":["Count"],"splitBy":"Country"}""")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"topN":12,"other":true}""")]
    [InlineData("""{"kind":"Column","measures":["Count"],"groupBy":["Country"],"topN":12,"other":true}""")]
    [InlineData("""{"kind":"Column","measures":["Count"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked","topN":12}""")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"splitBy":"Channel","arrangement":"Stacked100","topN":12}""")]
    [InlineData("""{"kind":"Donut","measures":["Count"],"groupBy":["Channel"],"topN":7}""")]
    [InlineData("""{"kind":"Map","measures":["Count"],"groupBy":["Country"]}""")]
    [InlineData("""{"kind":"Table","measures":["Count","Unique"],"groupBy":["Day","Country"],"topN":40,"sortBy":"Country","sortDescending":false}""")]
    [InlineData("""{"kind":"Rows","topN":20,"sortBy":"Email"}""")]
    public void The_settings_form_gives_back_the_view_it_was_opened_with(string stored)
    {
        Assert.True(ReportViews.TryRead(stored, out var view));

        var given = TilePropertiesModel.From("Contacts", null, view, new Dictionary<string, TileFilterRule>(), ProbeSchema()).ToView(ProbeSchema());

        Assert.Equal(ReportViews.Write(view!), ReportViews.Write(given!));
    }

    // Bug: what was picked for one view stays behind in a hidden field and is saved with another view, which then can't be shown.
    [Theory]
    [InlineData("Number", """{"kind":"Number","measures":["Count"]}""")]
    [InlineData("Line", """{"kind":"Line","measures":["Count","Unique"],"splitBy":"Channel"}""")]
    [InlineData("Bar", """{"kind":"Bar","measures":["Count"],"groupBy":["Day"],"splitBy":"Channel","arrangement":"Stacked"}""")]
    [InlineData("Column", """{"kind":"Column","measures":["Count"],"groupBy":["Day"],"splitBy":"Channel","arrangement":"Stacked"}""")]
    [InlineData("Donut", """{"kind":"Donut","measures":["Count"],"groupBy":["Day"]}""")]
    [InlineData("Map", """{"kind":"Map","measures":["Count"],"groupBy":["Country"]}""")]
    [InlineData("Table", """{"kind":"Table","measures":["Count","Unique"],"groupBy":["Day","Channel"]}""")]
    [InlineData("Rows", """{"kind":"Rows","topN":50}""")]
    public void Only_the_fields_of_the_chosen_view_are_saved(string kind, string expected)
    {
        var filled = new TilePropertiesModel
        {
            TileView = kind,
            TileMeasure = "Count",
            TileMeasures = ["Count", "Unique"],
            TileGroupBy = "Day",
            TileMapBy = "Country",
            TileGroupings = ["Day", "Channel"],
            TileSplitBy = "Channel",
            TileArrangement = "Stacked",
        };
        Assert.True(ReportViews.TryRead(expected, out var view));

        Assert.Equal(ReportViews.Write(view!), ReportViews.Write(filled.ToView(ProbeSchema())!));
    }

    // Bug: a chart is stacked, its measure is changed to a unique count, and the hidden choice makes the tile ask for configuration it doesn't show.
    [Fact]
    public void A_measure_that_does_not_add_up_is_saved_side_by_side()
    {
        var filled = new TilePropertiesModel { TileView = "Bar", TileMeasure = "Unique", TileGroupBy = "Country", TileSplitBy = "Channel", TileArrangement = "Stacked" };

        var view = filled.ToView(ProbeSchema())!;

        Assert.Equal(("Channel", ReportArrangement.Clustered), (view.SplitBy, view.Arrangement));
        Assert.Null(ReportViews.FindProblem(view, ProbeSchema()));
    }

    /// <summary>Describes <see cref="ProbeSource"/>.</summary>
    /// <returns>Its fields.</returns>
    private static ReportSourceSchema ProbeSchema()
    {
        var description = new ReportDataSourceBuilder();
        new ProbeSource(new()).Describe(description);
        return description.Build([]);
    }

    [Theory]
    [InlineData("columns reordered")]
    [InlineData("extra column")]
    [InlineData("more rows than the limit")]
    [InlineData("row longer than the columns")]
    public async Task An_answer_other_than_the_request_is_an_error_not_shown(string answer)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Table","measures":["Count","Unique"],"groupBy":["Country"],"topN":2}""");
        harness.Source.Behavior = query => answer switch
        {
            // Both measures are numbers, so swapped columns would show plausible but wrong values.
            "columns reordered" => new ReportRows(["Country", "Unique", "Count"], [["NL", 1, 5]]),
            "extra column" => new ReportRows(["Country", "Count", "Unique", "Channel"], [["NL", 5, 1, "web"]]),
            "more rows than the limit" => new ReportRows(query.ResultColumns, [["NL", 5, 1], ["DE", 4, 1], ["FR", 3, 1]]),
            "row longer than the columns" => new ReportRows(query.ResultColumns, [["NL", 5, 1, 99]]),
            _ => throw new ArgumentOutOfRangeException(nameof(answer)),
        };

        var outcome = await harness.Load();

        Assert.Equal(TileState.Error, outcome.State);
        Assert.Contains(harness.Logger.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("Tests.Source", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Count", true, 7, "A=70|B=60|C=50|D=40|E=30|Other=30")]
    [InlineData("Count", false, 7, "A=70|B=60|C=50|D=40|E=30")]
    [InlineData("Unique", true, 7, "A=70|B=60|C=50|D=40|E=30")]
    [InlineData("Count", true, 5, "A=70|B=60|C=50|D=40|E=30")]
    public async Task A_breakdown_keeps_the_top_groups_and_folds_the_rest_into_Other_only_when_it_can(string measure, bool other, int groups, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Bar","measures":["{{measure}}"],"groupBy":["Country"],"topN":5,"other":{{(other ? "true" : "false")}}}""");
        harness.Source.AnswerWith([.. new[] { ("C", 50), ("A", 70), ("E", 30), ("D", 40), ("B", 60), ("G", 10), ("F", 20) }.Take(groups)
            .Select(group => new object?[] { group.Item1, group.Item2 })]);

        var outcome = await harness.Load();

        var breakdown = Assert.IsType<BreakdownResult>(outcome.Result);
        Assert.Equal(expected, string.Join("|", breakdown.Rows.Select(row => $"{row.Label}={row.Value}")));
    }

    // Bug: a filter value paired with the wrong label makes a click filter the page to another channel than the one clicked.
    [Theory]
    [InlineData("Bar")]
    [InlineData("Line")]
    public async Task Each_bar_or_line_of_a_linked_dimension_carries_its_own_filter_value_and_none_carries_none(string kind)
    {
        using var harness = new LoaderHarness();
        harness.Limits.MoreOptions = ["email", "c", "d", "e", "f"];
        harness.Tiles.AddSource(1, kind == "Bar"
            ? """{"kind":"Bar","measures":["Count"],"groupBy":["Channel"],"topN":5,"other":true}"""
            : """{"kind":"Line","measures":["Count"],"splitBy":"Channel"}""");
        // Two channels share the name "D"; they stay two items, told apart by their values.
        object?[][] rows = [["Web", "web", 9], [null, null, 7], ["Email", "email", 5], ["F", "f", 1], ["D", "e", 2], ["D", "d", 3], ["C", "c", 4]];
        harness.Source.AnswerWith(kind == "Bar" ? rows : [.. rows.Select(row => (object?[])[monday, .. row])]);

        var outcome = await harness.Load(from: monday);

        var links = outcome.Result switch
        {
            BreakdownResult breakdown => (breakdown.Filter, breakdown.Rows.Select(row => $"{row.Label}={row.FilterValue}")),
            SeriesResult series => (series.Filter, series.Series.Select(line => $"{line.Name}={line.FilterValue}")),
            _ => throw new InvalidOperationException("Not a chart."),
        };
        Assert.Equal("Tests.Channel", links.Filter);
        Assert.Equal("Web=web|(none)=|Email=email|C=c|D (d)=d|Other=", string.Join("|", links.Item2));
    }

    // Bug: the map cuts at the bar chart's top N, or drops the groups without a country, so its countries add up to less than the tile's total;
    // or adds up unique contacts across those groups, counting people twice.
    [Theory]
    [InlineData("Count", "No country=6")]
    [InlineData("Unique", "(none)=4|Atlantis=2")]
    public async Task A_map_shows_every_country_and_keeps_the_groups_without_one_added_up_only_when_they_add_up(string measure, string unplaced)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Map","measures":["{{measure}}"],"groupBy":["Country"]}""");
        var countries = Enumerable.Range(0, 60).Select(index => (object?[])[$"Country {index}", $"{(char)('A' + (index / 26))}{(char)('A' + (index % 26))}", 10 + index]);

        // "XX1" isn't a country code, so Atlantis can't be placed on the map.
        harness.Source.AnswerWith([.. countries, ["Germany", "de", 5], [null, null, 4], ["Atlantis", "XX1", 2]]);

        var map = Assert.IsType<BreakdownResult>((await harness.Load()).Result);

        Assert.Equal(BreakdownDisplay.Map, map.Display);
        Assert.Equal(61, map.Rows.Count(row => row.CountryCode is not null));
        Assert.Contains(map.Rows, row => row is { Label: "Germany", CountryCode: "DE" });
        Assert.Equal(unplaced, string.Join("|", map.Rows.Where(row => row.CountryCode is null).Select(row => $"{row.Label}={row.Value}")));
        Assert.Equal(Enumerable.Range(10, 60).Sum() + 5 + 4 + 2, map.Rows.Sum(row => row.Value));
    }

    [Theory]
    [InlineData("Count", "A|B|C|D|E|Other")]
    [InlineData("Unique", "A|B|C|D|E")]
    public async Task A_split_line_keeps_the_five_largest_totals_and_folds_the_rest_into_Other(string measure, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Line","measures":["{{measure}}"],"splitBy":"Country"}""");

        // F has the largest single day but the sixth largest total, so ranking by a day instead of the total would keep it.
        harness.Source.AnswerWith(
            [monday, "A", 100],
            [monday, "B", 20], [monday.AddDays(1), "B", 20], [monday.AddDays(2), "B", 20],
            [monday, "C", 50],
            [monday, "D", 40],
            [monday, "E", 10], [monday.AddDays(1), "E", 10], [monday.AddDays(2), "E", 10],
            [monday.AddDays(3), "F", 25],
            [monday, "G", 3], [monday.AddDays(1), "G", 2]);

        // Unique counts don't add up over days, so the source is also asked for each group's value over the whole range.
        var days = harness.Source.Behavior;
        harness.Source.Behavior = query => query.GroupBy.Count == 2 ? days(query)
            : new ReportRows(query.ResultColumns, [.. new object?[][] { ["A", 70], ["B", 60], ["C", 50], ["D", 40], ["E", 30], ["F", 25], ["G", 5] }.Take(query.Limit)]);

        var outcome = await harness.Load(from: monday);

        var series = Assert.IsType<SeriesResult>(outcome.Result).Series;
        Assert.Equal(expected, string.Join("|", series.Select(line => line.Name)));
        if (expected.EndsWith("Other", StringComparison.Ordinal))
        {
            Assert.Equal(30, series[^1].Points.Sum(point => point.Value));
        }
    }

    // Bug: a group of the data that happens to be called "Other" is drawn and explained as the rest of the groups.
    [Fact]
    public async Task Only_the_row_that_adds_up_the_rest_is_marked_as_the_rest()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Bar","measures":["Count"],"groupBy":["Country"],"topN":5,"other":true}""");
        harness.Source.AnswerWith(["Other", 60], ["B", 50], ["C", 40], ["D", 30], ["E", 20], ["F", 10]);

        var rows = Assert.IsType<BreakdownResult>((await harness.Load()).Result).Rows;

        Assert.Equal([("Other", false), ("Other", true)], rows.Where(row => row.Label == "Other").Select(row => (row.Label, row.IsOther)));
    }

    // Bug: averages are ranked by adding up their days, so a group with few days loses its line to groups with lower averages.
    [Fact]
    public async Task A_split_line_of_an_average_keeps_the_group_with_the_highest_average_over_the_range()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Line","measures":["Unique"],"splitBy":"Country"}""");
        string[] steady = ["B", "C", "D", "E", "F"];
        object?[][] days = [[monday, "A", 100], .. steady.SelectMany(group => Enumerable.Range(0, 7).Select(day => (object?[])[monday.AddDays(day), group, 20]))];
        object?[][] range = [["A", 100], .. steady.Select(group => (object?[])[group, 20])];
        harness.Source.Behavior = query => new ReportRows(query.ResultColumns, [.. (query.GroupBy.Count == 2 ? days : range).Take(query.Limit)]);

        var outcome = await harness.Load(from: monday);

        Assert.Equal("A|B|C|D|E", string.Join("|", Assert.IsType<SeriesResult>(outcome.Result).Series.Select(line => line.Name)));
    }

    // Bug: a donut that leaves groups out shows shares of the groups it kept as if they were shares of everything, or a donut of unique
    // contacts adds up its groups and counts people twice.
    [Theory]
    [InlineData("Count", false, 280)]
    [InlineData("Count", true, 280)]
    [InlineData("Unique", false, null)]
    public async Task A_donuts_total_counts_every_group_and_is_missing_when_the_groups_do_not_add_up(string measure, bool other, int? expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Donut","measures":["{{measure}}"],"groupBy":["Country"],"topN":5,"other":{{(other ? "true" : "false")}}}""");
        object?[][] groups = [["A", 70], ["B", 60], ["C", 50], ["D", 40], ["E", 30], ["F", 20], ["G", 10]];
        harness.Source.Behavior = query => new ReportRows(query.ResultColumns, query.GroupBy.Count == 0 ? [[280]] : [.. groups.Take(query.Limit)]);

        var outcome = await harness.Load();

        Assert.Equal(expected, Assert.IsType<BreakdownResult>(outcome.Result).Total);
    }

    // Bug: a line runs straight across days without orders, or shows an average of 0 for days that have none.
    [Theory]
    [InlineData("""{"kind":"Line","measures":["Count"]}""", "06-08=5|06-09=0|06-10=7|06-11=0")]
    [InlineData("""{"kind":"Line","measures":["Unique"]}""", "06-08=5|06-10=7")]
    [InlineData("""{"kind":"Line","measures":["Count"],"grain":"Week"}""", "06-08=12")]
    public async Task A_line_shows_empty_days_as_zero_unless_the_measure_has_no_value_then(string view, string expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, view);
        harness.Source.AnswerWith([monday, 5], [monday.AddDays(2), 7]);

        var outcome = await harness.Load(from: monday, to: monday.AddDays(3));

        var points = Assert.Single(Assert.IsType<SeriesResult>(outcome.Result).Series).Points;
        Assert.Equal(expected, string.Join("|", points.Select(point => $"{point.Day:MM-dd}={point.Value}")));
    }

    // Bug: a range without data makes a split Line answer with no series, which fails the result's limits and shows as an error.
    [Theory]
    [InlineData("""{"kind":"Line","measures":["Count"],"splitBy":"Country"}""")]
    [InlineData("""{"kind":"Line","measures":["Count"]}""")]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Country"]}""")]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Country"]}""")]
    [InlineData("""{"kind":"Rows"}""")]
    public async Task A_view_whose_source_finds_nothing_shows_no_data_instead_of_an_error(string view)
    {
        using var harness = new LoaderHarness();
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, view);
        harness.Source.AnswerWith();

        var outcome = await harness.Load();

        Assert.Equal(ReportViews.NoDataMessage, Assert.IsType<EmptyReportResult>(outcome.Result).Message);
    }

    // Bug: a rising bounce rate shows in green, or a rising number of contacts in red.
    [Theory]
    [InlineData("Unique", true)]
    [InlineData("Count", false)]
    public async Task A_number_says_whether_lower_is_better(string measure, bool lowerIsBetter)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Number","measures":["{{measure}}"],"compare":true}""");
        harness.Source.AnswerWith([5]);

        Assert.Equal(lowerIsBetter, Assert.IsType<KpiResult>((await harness.Load()).Result).LowerIsBetter);
    }

    // Bugs: for people who may not list the records behind it, a rising bounce rate shows in green, or a target as the previous period.
    [Fact]
    public async Task A_number_without_its_records_says_the_same()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(5, 4, ReportFormat.Number) { LowerIsBetter = true, Comparison = ReportComparison.Target, RecordsKey = "all" });

        var number = Assert.IsType<KpiResult>((await harness.Load()).Result);

        Assert.Null(number.RecordsKey);
        Assert.True(number.LowerIsBetter);
        Assert.Equal(ReportComparison.Target, number.Comparison);
    }

    // Bug: a month without orders shows an average order value of $0.00, and as the previous period it makes this month look like growth.
    [Fact]
    public async Task An_average_of_nothing_is_no_data_not_zero()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Unique"],"compare":true}""");
        harness.Tiles.AddSource(2, """{"kind":"Bar","measures":["Unique"],"groupBy":["Country"]}""");
        harness.Tiles.AddSource(3, """{"kind":"Table","measures":["Count","Unique"],"groupBy":["Country"]}""");

        harness.Source.Behavior = query => new ReportRows(query.ResultColumns, [query.ResultColumns.Select(column => column == "Country" ? "Malta" : (object?)null).ToArray()]);
        var number = await harness.Load(1);
        var bar = await harness.Load(2);
        var table = await harness.Load(3);
        harness.Source.Behavior = query => new ReportRows(query.ResultColumns, [[query.Context.To == new DateOnly(2026, 6, 14) ? 5 : null]]);
        var compared = await harness.Load(1, from: new DateOnly(2026, 6, 8), to: new DateOnly(2026, 6, 14));

        Assert.IsType<EmptyReportResult>(number.Result);
        Assert.IsType<EmptyReportResult>(bar.Result);
        Assert.Equal(["Malta", 0m, null], Assert.Single(Assert.IsType<TableResult>(table.Result).Rows));
        Assert.Equal((5m, null), (Assert.IsType<KpiResult>(compared.Result).Value, ((KpiResult)compared.Result!).PreviousValue));
    }

    [Fact]
    public async Task Customer_Data_Platform_is_read_on_every_load_and_reaches_the_query()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"]}""");

        await harness.Load();
        harness.CustomerDataPlatform = true;
        await harness.Load();

        Assert.Equal([false, true], harness.Source.Queries.Select(query => query.Context.CustomerDataPlatform));
    }

    [Theory]
    [InlineData("Tests.WithoutCdp", false, true)]
    [InlineData("Tests.WithoutCdp", true, false)]
    [InlineData("Tests.WithCdp", false, false)]
    [InlineData("Tests.WithCdp", true, true)]
    [InlineData("Tests.Source", true, true)]
    public async Task A_source_only_for_the_other_contact_model_is_neither_offered_nor_queried(string source, bool customerDataPlatform, bool available)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"]}""", source);

        // Loaded once in the contact model it was made for, so a cached result exists when the model changes.
        harness.CustomerDataPlatform = source == "Tests.WithCdp";
        await harness.Load();
        int queries = harness.Source.Queries.Count;
        harness.CustomerDataPlatform = customerDataPlatform;

        var outcome = await harness.Load();
        var offered = await harness.Registry.ListUsable(customerDataPlatform, permission => Task.FromResult(permission == "Tests.Secret"));

        Assert.Equal(available ? TileState.Loaded : TileState.NotAvailable, outcome.State);
        Assert.Equal(available, offered.Any(component => component.Identifier == source));
        if (!available)
        {
            Assert.Equal(queries, harness.Source.Queries.Count);
        }
    }

    [Fact]
    public async Task The_picker_leaves_out_what_the_user_has_no_permission_for()
    {
        using var harness = new LoaderHarness();

        var offered = await harness.Registry.ListUsable(false, _ => Task.FromResult(false));

        Assert.Empty(offered);
    }
}
