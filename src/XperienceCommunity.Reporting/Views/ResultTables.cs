using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Views;

/// <summary>Shows any result as a table, for places without charts.</summary>
internal static class ResultTables
{
    /// <summary>
    /// Turns a result into columns and rows: a figure with its previous one, a line chart with a row per day, week or month, groups with
    /// their values, or the table itself. Days are <see cref="DateOnly"/> cells; a point a line doesn't have is null.
    /// </summary>
    /// <param name="tile">The tile, for its title and view.</param>
    /// <param name="result">The loaded result.</param>
    /// <param name="component">The tile's data source or widget.</param>
    /// <returns>The table, not bound by the limits of a widget's table; null when there is no data.</returns>
    public static TableResult? From(StoredTile tile, ReportResult result, ReportComponentRegistration component)
    {
        var view = tile.Kind == ReportComponentKind.DataSource && ReportViews.TryRead(tile.View, out var read) ? read : null;
        switch (result)
        {
            case KpiResult { PreviousValue: { } previous } number:
                return new([new(tile.Title, number.Format), new("Previous period", number.Format)], [[number.Value, previous]]);

            case KpiResult number:
                return new([new(tile.Title, number.Format)], [[number.Value]]);

            case SeriesResult lines:
                string header = view?.Grain switch { ReportGrain.Week => "Week of", ReportGrain.Month => "Month of", ReportGrain.Day or null or _ => "Day" };
                var values = lines.Series.Select(line => line.Points.GroupBy(point => point.Day).ToDictionary(points => points.Key, points => points.Last().Value)).ToList();
                return new(
                    [new(header, ReportFormat.Text), .. lines.Series.Select(line => new ReportTableColumn(line.Name, lines.Format))],
                    [.. values.SelectMany(line => line.Keys).Distinct().Order().Select(day => (IReadOnlyList<object?>)
                        [day, .. values.Select(line => line.TryGetValue(day, out decimal value) ? value : (object?)null)])]);

            case BreakdownResult { Display: BreakdownDisplay.Funnel } funnel:
                return new(
                    [new("Step", ReportFormat.Text), new("Value", funnel.Format), new("Of the first step", ReportFormat.Percent), new("From the step before", ReportFormat.Percent)],
                    [.. funnel.Rows.Select((row, index) => (IReadOnlyList<object?>)
                        [row.Label, row.Value, Share(row.Value, funnel.Rows[0].Value), index == 0 ? null : Share(row.Value, funnel.Rows[index - 1].Value)])]);

            case BreakdownResult groups:
                return new(
                    [new(component.Schema?.Find(view?.GroupBy.FirstOrDefault())?.DisplayName ?? "Group", ReportFormat.Text), new("Value", groups.Format)],
                    [.. groups.Rows.Select(row => (IReadOnlyList<object?>)[row.Label, row.Value])]);

            default:
                return result as TableResult;
        }
    }

    /// <summary>Gives a funnel step's value as a fraction of another step's.</summary>
    /// <param name="value">The step's value.</param>
    /// <param name="of">The other step's value.</param>
    /// <returns>The fraction; null when the other step is 0, which has no rate.</returns>
    private static decimal? Share(decimal value, decimal of) => of == 0 ? null : value / of;
}
