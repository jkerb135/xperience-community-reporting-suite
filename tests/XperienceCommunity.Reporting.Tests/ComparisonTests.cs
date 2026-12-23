using System.Globalization;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Number tiles compared with the previous period, last year or a target.</summary>
public class ComparisonTests
{
    /// <summary>Reads a day.</summary>
    /// <param name="text">The day, as yyyy-MM-dd.</param>
    /// <returns>The day.</returns>
    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Describes a source with a count, an average and a rate.</summary>
    /// <returns>The description.</returns>
    private static ReportSourceSchema Schema()
    {
        var problems = new List<string>();
        var schema = new ReportDataSourceBuilder().TimeDimension("Created", "Created")
            .Measure("Count", "Orders", ReportFormat.Number)
            .Measure("Average", "Average order", ReportFormat.Number, additive: false)
            .Measure("Rate", "Open rate", ReportFormat.Percent, additive: false)
            .Build(problems);
        Assert.Empty(problems);
        return schema;
    }

    // Bugs: February 29 fails the tile, or a range over the new year is compared with the wrong year.
    [Theory]
    [InlineData("2024-02-29", "2024-02-29", "2023-02-28", "2023-02-28")]
    [InlineData("2024-02-01", "2024-02-29", "2023-02-01", "2023-02-28")]
    [InlineData("2025-12-20", "2026-01-10", "2024-12-20", "2025-01-10")]
    public async Task Last_year_asks_for_the_same_dates_one_year_earlier(string from, string to, string lastYearFrom, string lastYearTo)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"],"compare":"LastYear"}""");
        harness.Source.Behavior = query => new ReportRows(query.ResultColumns, [[query.Context.From == Day(from) ? 8 : 5]]);

        var number = Assert.IsType<KpiResult>((await harness.Load(from: Day(from), to: Day(to))).Result);

        Assert.Equal((8m, 5m, ReportComparison.LastYear), (number.Value, number.PreviousValue!.Value, number.Comparison));
        Assert.Equal((Day(lastYearFrom), Day(lastYearTo)), (harness.Source.Queries[^1].Context.From, harness.Source.Queries[^1].Context.To));
    }

    // Bug: tiles saved while comparing was a checkbox lose their comparison, or all of their view, after an update.
    [Theory]
    [InlineData("true", nameof(ReportComparison.PreviousPeriod))]
    [InlineData("false", nameof(ReportComparison.None))]
    [InlineData("\"lastYear\"", nameof(ReportComparison.LastYear))]
    [InlineData("\"Yesterday\"", null)]
    [InlineData("\"7\"", null)]
    public void A_stored_checkbox_still_compares_with_the_previous_period(string stored, string? expected)
    {
        bool read = ReportViews.TryRead($$"""{"kind":"Number","measures":["Count"],"compare":{{stored}}}""", out var view);

        Assert.Equal(expected is not null, read);
        Assert.Equal(expected, view?.Compare.ToString());
    }

    // Bugs: a week is measured against a whole month's target, a range over two months uses the days of one, or an average against a part of its target.
    [Theory]
    [InlineData("Count", "2026-04-01", "2026-04-07", 700)]
    [InlineData("Count", "2026-04-01", "2026-04-30", 3000)]
    [InlineData("Count", "2026-04-16", "2026-05-31", 4500)]
    [InlineData("Count", "2025-12-01", "2026-02-14", 7500)]
    [InlineData("Unique", "2026-04-01", "2026-04-07", 3000)]
    public async Task A_target_takes_the_share_of_the_range_unless_the_measure_does_not_add_up(string measure, string from, string to, int expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, $$"""{"kind":"Number","measures":["{{measure}}"],"compare":"Target","target":3000}""");
        harness.Source.AnswerWith([5]);

        var number = Assert.IsType<KpiResult>((await harness.Load(from: Day(from), to: Day(to))).Result);

        Assert.Equal(ReportComparison.Target, number.Comparison);
        Assert.Equal(expected, Math.Round(number.PreviousValue!.Value, 6));
    }

    // Bug: a tile without a usable target is saved and then fails when it loads.
    [Theory]
    [InlineData(""","target":0.5""", true)]
    [InlineData("", false)]
    [InlineData(""","target":0""", false)]
    [InlineData(""","target":-3""", false)]
    [InlineData(""","target":3,"date":"" """, false)]
    public void A_target_must_be_greater_than_0_and_needs_a_range(string target, bool fits)
    {
        Assert.True(ReportViews.TryRead($$"""{"kind":"Number","measures":["Count"],"compare":"Target"{{target}}}""", out var view));
        var sql = new ReportDataSourceBuilder();
        new SqlReportDataSourceBuilder(sql).From("OM_Contact c").TimeDimension("Created", "Created", "c.ContactCreated").Count("Count", "Contacts");

        Assert.Equal(fits, ReportViews.FindProblem(view!, sql.Build([])) is null);
    }

    // Bug: applying a tile's settings without a change multiplies its target, or an editor who types 25 for 25% gets 2,500%.
    [Theory]
    [InlineData("Count", 3000, 3000.0, null)]
    [InlineData("Average", 40.5, null, 40.5)]
    [InlineData("Rate", 0.25, null, 25.0)]
    public void The_form_shows_a_target_as_people_type_it_and_gives_it_back(string measure, double stored, double? monthly, double? other)
    {
        var view = ReportView.Number(measure, ReportComparison.Target, (decimal)stored).View;

        var form = TilePropertiesModel.From("Tile", null, view, new Dictionary<string, TileFilterRule>(), Schema());

        Assert.Equal(((decimal?)monthly, (decimal?)other), (form.TileMonthlyTarget, form.TileTarget));
        Assert.Equal((ReportComparison.Target, (decimal?)stored), (form.ToView(Schema())!.Compare, form.ToView(Schema())!.Target));
    }

    // Bug: an email or an export calls last year's figure or a target the previous period.
    [Theory]
    [InlineData(ReportComparison.PreviousPeriod, "Up 25% vs previous period (4)", "Previous period")]
    [InlineData(ReportComparison.LastYear, "Up 25% vs last year (4)", "Same period last year")]
    [InlineData(ReportComparison.Target, "125% of target (4)", "Target")]
    public async Task Emails_and_tables_name_what_a_number_is_compared_with(ReportComparison comparison, string text, string header)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        var tile = (await harness.Tiles.Find(1, CancellationToken.None))!;
        var number = new KpiResult(5, 4, ReportFormat.Number) { Comparison = comparison };

        Assert.Equal(text, Assert.Single(EmailReportBlock.For(tile, TileOutcome.Loaded(number), null).Notes));
        Assert.Equal(header, ResultTables.From(tile, number, null!)!.Columns[1].Header);
    }

    // Bug: a widget's target of 0 shows as an infinite percentage.
    [Theory]
    [InlineData(ReportComparison.Target, 0, "Error")]
    [InlineData(ReportComparison.None, 4, "Error")]
    [InlineData(ReportComparison.LastYear, 0, "Loaded")]
    public async Task A_widget_must_say_what_it_compares_with_and_have_a_target_above_0(ReportComparison comparison, int comparedWith, string state)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(5, comparedWith, ReportFormat.Number) { Comparison = comparison });

        Assert.Equal(Enum.Parse<TileState>(state), (await harness.Load()).State);
    }

    // Bug: a dashboard an assistant copies, or a developer adds as code, compares with something else than the original.
    [Fact]
    public async Task An_assistant_and_the_generated_code_keep_the_comparison()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var functions = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();
        static AssistantTile Tile(string? compare, decimal? target = null) =>
            new() { Component = "Tests.Source", Title = "Tile", View = new AssistantView { Kind = "number", Measures = ["Count"], Compare = compare, Target = target } };

        var saved = await functions.Save(new("Tests.Compared", "Compared", 30, null, [Tile("previousPeriod"), Tile("lastYear"), Tile("target", 2500.5M), Tile(null)]),
            replace: false, CancellationToken.None);
        var refused = await functions.Save(new("Tests.Refused", "Refused", 30, null, [Tile("yesterday")]), replace: false, CancellationToken.None);
        var read = await functions.GetDashboard("Tests.Compared", CancellationToken.None);
        var code = await functions.GetCode("Tests.Compared", CancellationToken.None);

        Assert.Null(saved.Problems);
        Assert.Contains(refused.Problems!, problem => problem.Contains("lastYear", StringComparison.Ordinal));
        Assert.Equal([("previousPeriod", null), ("lastYear", null), ("target", 2500.5M), ("none", null)], read!.Tiles!.Select(tile => (tile.View!.Compare, tile.View.Target)));
        Assert.Contains("ReportView.Number(\"Count\", compare: true)", code!.Code, StringComparison.Ordinal);
        Assert.Contains("ReportView.Number(\"Count\", ReportComparison.LastYear)", code.Code, StringComparison.Ordinal);
        Assert.Contains("ReportView.Number(\"Count\", ReportComparison.Target, target: 2500.5M)", code.Code, StringComparison.Ordinal);
    }
}
