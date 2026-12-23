using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Exporting tiles: who may, what the file holds, the row limit, the cache and the log.</summary>
public class ExportTests
{
    /// <summary>A Rows view that shows 2 rows on the dashboard.</summary>
    private const string TwoRows = """{"kind":"Rows","topN":2,"sortBy":"Score","sortDescending":true}""";

    /// <summary>Creates the services with dashboard 1.</summary>
    /// <param name="configure">Sets the reporting options.</param>
    private static LoaderHarness Harness(Action<ReportingOptions>? configure = null)
    {
        var harness = new LoaderHarness(configure) { Applications = RecordsTests.Allowed };
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Sales", "Sales & Café", 30));
        return harness;
    }

    [Theory]
    [InlineData("Tests.Secret")]
    [InlineData(ReportingPermissions.Export)]
    public async Task Exporting_needs_the_export_permission_and_the_tiles_own_permission(string onlyPermission)
    {
        using var harness = Harness();
        harness.Tiles.AddSource(1, TwoRows);
        harness.Source.AnswerWith(["ana@example.com", 1]);

        var export = await harness.Export(onlyPermission);

        Assert.Null(export.Content);
        Assert.NotNull(export.Problem);
        Assert.Empty(harness.Source.Queries);
    }

    [Fact]
    public async Task The_file_holds_every_row_and_cells_can_neither_break_columns_nor_run_as_formulas()
    {
        using var harness = Harness();
        harness.Tiles.AddSource(1, TwoRows);
        harness.Source.AnswerWith(["Zoë, \"Zed\"\nLast", 9], ["=HYPERLINK(\"x\")", 8], ["+1", 7], ["-1", 6], ["@a", 5], ["\tb", 4], [null, -3.5m], ["plain", null]);

        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);

        Assert.Null(export.Problem);
        Assert.Equal(
            "\uFEFFEmail,Score\r\n\"Zoë, \"\"Zed\"\"\nLast\",9\r\n\"'=HYPERLINK(\"\"x\"\")\",8\r\n'+1,7\r\n'-1,6\r\n'@a,5\r\n'\tb,4\r\nplain,\r\n,-3.5\r\n",
            export.Content);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public async Task Data_with_more_rows_than_an_export_may_hold_is_refused_not_cut(int rows, bool exported)
    {
        using var harness = Harness(options => options.MaxExportRows = 3);
        harness.Tiles.AddSource(1, """{"kind":"Table","measures":["Count"],"groupBy":["Country"],"topN":1}""");
        harness.Source.AnswerWith([.. Enumerable.Range(1, rows).Select(row => new object?[] { $"Country {row}", row })]);

        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);

        Assert.Equal(exported, export.Content is not null);
        Assert.Equal(exported ? rows : 0, export.Rows);
        Assert.Equal(!exported, export.Problem?.Contains('3') == true);
    }

    [Fact]
    public async Task An_export_reads_the_data_again_and_leaves_the_tile_as_it_was()
    {
        using var harness = Harness();
        harness.Tiles.AddSource(1, TwoRows);
        harness.Source.AnswerWith(["old", 1]);
        await harness.Load();
        harness.Source.AnswerWith(["new 1", 3], ["new 2", 2], ["new 3", 1]);

        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);
        var tile = await harness.Load();

        Assert.Equal(3, export.Rows);
        Assert.Equal("old", Assert.Single(Assert.IsType<TableResult>(tile.Result).Rows)[0]);
    }

    [Fact]
    public async Task A_line_chart_exports_a_row_per_day_with_a_gap_where_a_line_has_no_value()
    {
        using var harness = Harness();
        harness.Tiles.Add(1);
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new SeriesResult(
            [new("Web", [new(new(2026, 6, 10), 0.125m), new(new(2026, 6, 9), 1)]), new("Shop", [new(new(2026, 6, 10), 0.5m)])], ReportFormat.Percent));

        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);

        Assert.Equal("\uFEFFDay,Web,Shop\r\n2026-06-09,100%,\r\n2026-06-10,12.5%,50%\r\n", export.Content);
        Assert.StartsWith("sales-café-", export.FileName, StringComparison.Ordinal);
        Assert.EndsWith("-2026-06-09-2026-06-15.csv", export.FileName, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Every_export_and_refusal_is_logged_with_who_and_what_but_no_data(bool allowed)
    {
        using var harness = Harness();
        harness.Tiles.AddSource(1, TwoRows);
        harness.Source.AnswerWith(["ana@example.com", 987654]);

        await harness.Export(allowed ? ["Tests.Secret", ReportingPermissions.Export] : ["Tests.Secret"]);

        var entry = Assert.Single(harness.ExportLogger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("42", entry.Message, StringComparison.Ordinal);
        Assert.Contains("dashboard 1", entry.Message, StringComparison.Ordinal);
        Assert.Equal(allowed, entry.Message.Contains("Tests.Source, 2026-06-09 to 2026-06-15): 1 rows", StringComparison.Ordinal));
        Assert.DoesNotContain(entry.State, item => item.Value?.ToString() is { } value && (value.Contains("ana@", StringComparison.Ordinal) || value.Contains("987654", StringComparison.Ordinal)));
    }
}
