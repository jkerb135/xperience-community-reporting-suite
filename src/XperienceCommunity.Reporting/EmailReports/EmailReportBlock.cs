using System.Globalization;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>One tile as an email shows it: a line of text or a table. All of it is plain text, some of it typed by website visitors.</summary>
/// <param name="Title">The tile's title.</param>
/// <param name="Text">The figure, message or text, which can have line breaks; null when there is a table.</param>
/// <param name="Table">The table, or null.</param>
internal sealed record EmailReportBlock(string Title, string? Text, EmailReportTable? Table = null)
{
    /// <summary>Gets the smaller lines under the figure or table.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    /// <summary>Gets whether <see cref="Text"/> is something to read rather than a figure or message, which are larger.</summary>
    public bool IsProse { get; init; }

    /// <summary>Most rows of a table an email shows.</summary>
    public const int MaxRows = 10;

    /// <summary>Most points in time of a line chart, or of bars or columns by date, an email shows.</summary>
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

            // Also for a reader who could see the rows on the dashboard, because nobody gets them by email.
            _ when view?.Kind == ReportViewKind.Rows => new(tile.Title, ReportingText.Get("email.openforthis")),
            EmptyReportResult empty => new(tile.Title, empty.Message) { Notes = empty.Hint is { } hint ? [hint] : [] },
            KpiResult number => new(tile.Title, Format(number.Value, number.Format)) { Notes = number.PreviousValue is { } previous ? [Change(number, previous)] : [] },
            TextResult text => new(tile.Title, text.Text) { IsProse = true },
            SeriesResult or BreakdownResult or GroupedResult => Part(tile.Title, ResultTables.From(tile, outcome.Result, component!)!, last: IsInDateOrder(outcome.Result)),

            // The email stays in the site's email queue, where people without access to the dashboard can read it. So it never holds detail
            // rows, nor the table of a widget, which doesn't say whether it lists totals or people.
            TableResult table when view?.Kind == ReportViewKind.Table => Part(tile.Title, table),
            _ => new(tile.Title, ReportingText.Get("email.openforthis")),
        };
    }

    /// <summary>Checks whether a result's rows run from the oldest to the newest, so the last ones matter most.</summary>
    /// <param name="result">The result.</param>
    /// <returns>True for a line, and for bars and columns of dates; a donut of dates starts with its largest slice.</returns>
    private static bool IsInDateOrder(ReportResult? result) =>
        result is SeriesResult or BreakdownResult { Display: BreakdownDisplay.Bar or BreakdownDisplay.Column, Rows: [{ Day: not null }, ..] }
            or GroupedResult { Categories: [{ Day: not null }, ..] };

    /// <summary>Shows the first or last rows of a table, and says when it has more.</summary>
    /// <param name="title">The tile's title.</param>
    /// <param name="table">The table.</param>
    /// <param name="last">Whether to show the last points in time instead of the first rows.</param>
    /// <returns>The block.</returns>
    private static EmailReportBlock Part(string title, TableResult table, bool last = false)
    {
        int most = last ? MaxPoints : MaxRows;
        return new(title, null, new EmailReportTable(
            [.. table.Columns.Select(column => new EmailReportColumn(column.Header, column.Format.Kind != ReportFormatKind.Text))],
            [.. (last ? table.Rows.TakeLast(most) : table.Rows.Take(most)).Select(row => (IReadOnlyList<string>)
                [.. row.Select((cell, index) => last && cell is null ? "–" : Format(cell, table.Columns[index].Format))])]))
        {
            Notes = table.Rows.Count > most ? [ReportingText.Get(last ? "email.lastrows" : "email.firstrows", most, table.Rows.Count)] : [],
        };
    }

    /// <summary>Compares a figure with the previous period's, last year's or a target, as the dashboard does.</summary>
    /// <param name="number">The figure.</param>
    /// <param name="previous">The figure it is compared with.</param>
    /// <returns>The text; without a percentage when the other period's figure is 0.</returns>
    private static string Change(KpiResult number, decimal previous)
    {
        string other = Format(previous, number.Format);
        if (number.Comparison == ReportComparison.Target)
        {
            return ReportingText.Get("email.change.target", Format((double)number.Value / (double)previous, ReportFormat.Percent), other);
        }

        string before = ReportingText.Get(number.Comparison == ReportComparison.LastYear ? "email.change.lastyear" : "email.change.previous", other);
        if (previous == 0)
        {
            return before;
        }

        // As double, because a tiny previous value can take the quotient past what a decimal holds.
        double change = ((double)number.Value - (double)previous) / Math.Abs((double)previous);
        return change == 0
            ? ReportingText.Get("email.change.none", before)
            : ReportingText.Get(change > 0 ? "email.change.up" : "email.change.down", Format(Math.Abs(change), ReportFormat.Percent), before);
    }

    /// <summary>Shows a value in its format and the current culture.</summary>
    /// <param name="value">Text, a day, or a number of any type; null shows as empty.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    private static string Format(object? value, ReportFormat format)
    {
        if (value is not IFormattable number)
        {
            return value as string ?? string.Empty;
        }

        var culture = CultureInfo.CurrentCulture;
        if (value is DateOnly day)
        {
            return day.ToString("d", culture);
        }

        switch (format.Kind)
        {
            case ReportFormatKind.Percent:
                return number.ToString("#,0.#%", culture);
            case ReportFormatKind.Currency:
                return $"{number.ToString("#,0.00", culture)} {format.CurrencyCode}";
            case ReportFormatKind.Duration:
                // The two largest units that matter: "1h 5m", "3m 20s", "45s".
                double seconds = Math.Round(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                (double Amount, string Unit)[] parts = [(Math.Floor(seconds / 3600), ReportingText.Get("duration.hours")), (Math.Floor(seconds % 3600 / 60), ReportingText.Get("duration.minutes")), (seconds % 60, ReportingText.Get("duration.seconds"))];
                var shown = parts.SkipWhile(part => part.Amount <= 0).Take(2).Where(part => part.Amount > 0).Select(part => $"{part.Amount.ToString("0", culture)}{part.Unit}");
                return string.Join(' ', shown) is { Length: > 0 } text ? text : "0s";
            case ReportFormatKind.Number:
            case ReportFormatKind.Text:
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
