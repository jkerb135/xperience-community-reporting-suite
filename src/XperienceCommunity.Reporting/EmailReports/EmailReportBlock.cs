using System.Globalization;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>One tile as an email shows it: a line of text or a table. All of it is plain text, some of it typed by website visitors.</summary>
/// <param name="Title">The tile's title.</param>
/// <param name="Text">The figure or message; null when there is a table.</param>
/// <param name="Table">The table, or null.</param>
internal sealed record EmailReportBlock(string Title, string? Text, EmailReportTable? Table = null)
{
    /// <summary>Gets the smaller lines under the figure or table.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    /// <summary>Most rows of a table an email shows.</summary>
    public const int MaxRows = 10;

    /// <summary>Most points in time of a line chart an email shows.</summary>
    public const int MaxPoints = 14;

    /// <summary>Describes a loaded or refused tile, with numbers in the current culture.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="outcome">What its load gave.</param>
    /// <param name="component">Its data source or widget; null when no longer registered.</param>
    /// <returns>The block.</returns>
    public static EmailReportBlock For(StoredTile tile, TileOutcome outcome, ReportComponentRegistration? component)
    {
        var view = tile.Kind == ReportComponentKind.DataSource && ReportViews.TryRead(tile.View, out var read) ? read : null;
        return outcome.Result switch
        {
            null => new(tile.Title, outcome.Message),
            EmptyReportResult empty => new(tile.Title, empty.Message),
            KpiResult number => new(tile.Title, Format(number.Value, number.Format)) { Notes = number.PreviousValue is { } previous ? [Change(number, previous)] : [] },
            SeriesResult lines => Lines(tile.Title, lines, view?.Grain ?? ReportGrain.Day),
            BreakdownResult groups => FirstRows(tile.Title,
                [new(component?.Schema?.Find(view?.GroupBy.FirstOrDefault())?.DisplayName ?? "Group", false), new("Value", true)],
                [.. groups.Rows.Select(row => (IReadOnlyList<string>)[row.Label, Format(row.Value, groups.Format)])]),

            // The email stays in the site's email queue, where people without access to the dashboard can read it. So it never holds detail
            // rows, nor the table of a widget, which doesn't say whether it lists totals or people.
            TableResult table when view?.Kind == ReportViewKind.Table => FirstRows(tile.Title,
                [.. table.Columns.Select(column => new EmailReportColumn(column.Header, column.Format.Kind != ReportFormatKind.Text))],
                [.. table.Rows.Select(row => (IReadOnlyList<string>)[.. row.Select((cell, index) => Format(cell, table.Columns[index].Format))])]),
            _ => new(tile.Title, "Open the dashboard to see this."),
        };
    }

    /// <summary>Shows the last points of a line chart as a table, one row per day, week or month.</summary>
    /// <param name="title">The tile's title.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="grain">What a point stands for.</param>
    /// <returns>The block.</returns>
    private static EmailReportBlock Lines(string title, SeriesResult lines, ReportGrain grain)
    {
        var days = lines.Series.SelectMany(line => line.Points).Select(point => point.Day).Distinct().Order().ToList();
        var values = lines.Series.Select(line => line.Points.GroupBy(point => point.Day).ToDictionary(points => points.Key, points => points.Last().Value)).ToList();
        var header = grain switch { ReportGrain.Week => "Week of", ReportGrain.Month => "Month of", _ => "Day" };
        return new(title, null, new EmailReportTable(
            [new(header, false), .. lines.Series.Select(line => new EmailReportColumn(line.Name, true))],
            [.. days.TakeLast(MaxPoints).Select(day => (IReadOnlyList<string>)
                [day.ToString("d", CultureInfo.CurrentCulture), .. values.Select(line => line.TryGetValue(day, out var value) ? Format(value, lines.Format) : "–")])]))
        {
            Notes = days.Count > MaxPoints ? [$"The last {MaxPoints} of {days.Count}. The dashboard shows them all."] : [],
        };
    }

    /// <summary>Shows the first rows of a table.</summary>
    /// <param name="title">The tile's title.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">Every row.</param>
    /// <returns>The block.</returns>
    private static EmailReportBlock FirstRows(string title, IReadOnlyList<EmailReportColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows) =>
        new(title, null, new EmailReportTable(columns, [.. rows.Take(MaxRows)]))
        {
            Notes = rows.Count > MaxRows ? [$"The first {MaxRows} of {rows.Count}. The dashboard shows them all."] : [],
        };

    /// <summary>Compares a figure with the previous period's, as the dashboard does.</summary>
    /// <param name="number">The figure.</param>
    /// <param name="previous">The previous period's figure.</param>
    /// <returns>The text; without a percentage when the previous figure is 0.</returns>
    private static string Change(KpiResult number, decimal previous)
    {
        var versus = $"vs previous period ({Format(previous, number.Format)})";
        if (previous == 0)
        {
            return versus;
        }

        // As double, because a tiny previous value can take the quotient past what a decimal holds.
        var change = ((double)number.Value - (double)previous) / Math.Abs((double)previous);
        return change == 0 ? $"No change {versus}" : $"{(change > 0 ? "Up" : "Down")} {Format(Math.Abs(change), ReportFormat.Percent)} {versus}";
    }

    /// <summary>Shows a value in its format and the current culture.</summary>
    /// <param name="value">Text, or a number of any type; null shows as empty.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    private static string Format(object? value, ReportFormat format)
    {
        if (value is not IFormattable number)
        {
            return value as string ?? string.Empty;
        }

        var culture = CultureInfo.CurrentCulture;
        switch (format.Kind)
        {
            case ReportFormatKind.Percent:
                return number.ToString("#,0.#%", culture);
            case ReportFormatKind.Currency:
                return $"{number.ToString("#,0.00", culture)} {format.CurrencyCode}";
            case ReportFormatKind.Duration:
                // The two largest units that matter: "1h 5m", "3m 20s", "45s".
                var seconds = Math.Round(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                (double Amount, string Unit)[] parts = [(Math.Floor(seconds / 3600), "h"), (Math.Floor(seconds % 3600 / 60), "m"), (seconds % 60, "s")];
                var shown = parts.SkipWhile(part => part.Amount <= 0).Take(2).Where(part => part.Amount > 0).Select(part => $"{part.Amount.ToString("0", culture)}{part.Unit}");
                return string.Join(' ', shown) is { Length: > 0 } text ? text : "0s";
            default:
                return number.ToString("#,0.##", culture);
        }
    }
}

/// <summary>A table in an email.</summary>
/// <param name="Columns">The columns.</param>
/// <param name="Rows">The rows, one text per column.</param>
internal sealed record EmailReportTable(IReadOnlyList<EmailReportColumn> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>A column of a table in an email.</summary>
/// <param name="Header">The header.</param>
/// <param name="Numeric">Whether it holds numbers, which align right.</param>
internal sealed record EmailReportColumn(string Header, bool Numeric);
