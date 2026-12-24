using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Views;

/// <summary>Shows any result as a table, for places without charts.</summary>
internal static class ResultTables
{
    /// <summary>
    /// Turns a result into columns and rows: a figure with the one it is compared with, a line chart with a row per day, week or month, groups with
    /// their values or with a column per part, or the table itself. Days are <see cref="DateOnly"/> cells; a point a line doesn't have is null.
    /// </summary>
    /// <param name="tile">The tile, for its title and view.</param>
    /// <param name="result">The loaded result.</param>
    /// <param name="component">The tile's data source or widget.</param>
    /// <returns>The table, not bound by the limits of a widget's table; null when there is no data.</returns>
    public static TableResult? From(StoredTile tile, ReportResult result, ReportComponentRegistration component)
    {
        var view = tile.Kind == ReportComponentKind.DataSource && ReportViews.TryRead(tile.View, out var read) ? read : null;
        string GroupHeader() => component.Schema?.Find(view?.GroupBy.FirstOrDefault())?.DisplayName ?? ReportingText.Get("results.group");
        switch (result)
        {
            case KpiResult { PreviousValue: { } previous } number:
                return new([new(tile.Title, number.Format), new(NameOf(number.Comparison), number.Format)], [[number.Value, previous]]);

            case KpiResult number:
                return new([new(tile.Title, number.Format)], [[number.Value]]);

            case SeriesResult lines:
                string header = lines.Grain switch { ReportGrain.Week => ReportingText.Get("results.weekof"), ReportGrain.Month => ReportingText.Get("results.monthof"), ReportGrain.Day or _ => ReportingText.Get("results.day") };
                var values = lines.Series.Select(line => line.Points.GroupBy(point => point.Day).ToDictionary(points => points.Key, points => points.Last().Value)).ToList();
                return new(
                    [new(header, ReportFormat.Text), .. lines.Series.Select(line => new ReportTableColumn(line.Name, lines.Format))],
                    [.. values.SelectMany(line => line.Keys).Distinct().Order().Select(day => (IReadOnlyList<object?>)
                        [day, .. values.Select(line => line.TryGetValue(day, out decimal value) ? value : (object?)null)])]);

            case BreakdownResult { Display: BreakdownDisplay.Funnel } funnel:
                return new(
                    [new(ReportingText.Get("results.step"), ReportFormat.Text), new(ReportingText.Get("results.value"), funnel.Format), new(ReportingText.Get("results.offirst"), ReportFormat.Percent), new(ReportingText.Get("results.ofprevious"), ReportFormat.Percent)],
                    [.. funnel.Rows.Select((row, index) => (IReadOnlyList<object?>)
                        [row.Label, row.Value, Share(row.Value, funnel.Rows[0].Value), index == 0 ? null : Share(row.Value, funnel.Rows[index - 1].Value)])]);

            case BreakdownResult groups:
                return new(
                    [new(GroupHeader(), ReportFormat.Text), new(ReportingText.Get("results.value"), groups.Format)],
                    [.. groups.Rows.Select(row => (IReadOnlyList<object?>)[row.Day is { } day ? day : row.Label, row.Value])]);

            case GroupedResult bars:
                return new(
                    [new(GroupHeader(), ReportFormat.Text), .. bars.Parts.Select(part => new ReportTableColumn(part.Name, bars.Format))],
                    [.. bars.Categories.Select((category, index) => (IReadOnlyList<object?>)[category.Day is { } day ? day : category.Label, .. bars.Parts.Select(part => (object?)part.Values[index])])]);

            default:
                return result as TableResult;
        }
    }

    /// <summary>Gives the header of the figure a number is compared with.</summary>
    /// <param name="comparison">What the figure is.</param>
    /// <returns>For example "Previous period".</returns>
    private static string NameOf(ReportComparison comparison) => ReportingText.Get(comparison switch
    {
        ReportComparison.LastYear => "results.lastyear",
        ReportComparison.Target => "results.target",
        ReportComparison.PreviousPeriod or ReportComparison.None or _ => "results.previousperiod",
    });

    /// <summary>Gives a funnel step's value as a fraction of another step's.</summary>
    /// <param name="value">The step's value.</param>
    /// <param name="of">The other step's value.</param>
    /// <returns>The fraction; null when the other step is 0, which has no rate.</returns>
    private static decimal? Share(decimal value, decimal of) => of == 0 ? null : value / of;
}
