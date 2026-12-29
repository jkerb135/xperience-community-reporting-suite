using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XperienceCommunity.Reporting.Export;

/// <summary>Writes a table as a CSV file a spreadsheet opens safely.</summary>
internal static partial class CsvFile
{
    /// <summary>Starts the file, so Excel reads it as UTF-8 and accents survive.</summary>
    private const char ByteOrderMark = '\uFEFF';

    /// <summary>
    /// Writes the headers and rows. Numbers are written in full with a decimal point, percentages with a percent sign, durations in seconds;
    /// times in a time zone the header names; a header also names
    /// the currency or the seconds. Text a spreadsheet would run as a formula gets an apostrophe in front.
    /// </summary>
    /// <param name="table">The table, its times as <see cref="DateTimeOffset"/> cells.</param>
    /// <param name="zone">The time zone to write times in.</param>
    /// <returns>The file's text, with a byte order mark and a line break after every row.</returns>
    public static string Write(TableResult table, TimeZoneInfo zone)
    {
        var text = new StringBuilder().Append(ByteOrderMark);
        AppendRow(table.Columns.Select((column, index) => Text(column.Format.Kind switch
        {
            ReportFormatKind.Currency => $"{column.Header} ({column.Format.CurrencyCode})",
            ReportFormatKind.Duration => ReportingText.Get("export.seconds", column.Header),
            ReportFormatKind.Number or ReportFormatKind.Percent or ReportFormatKind.Text or _ => table.Rows.Any(row => row[index] is DateTimeOffset) ? $"{column.Header} ({zone.Id})" : column.Header,
        })));
        foreach (var row in table.Rows)
        {
            AppendRow(row.Select((cell, index) => Cell(cell, table.Columns[index].Format, zone)));
        }

        return text.ToString();

        void AppendRow(IEnumerable<string> cells) => text.AppendJoin(',', cells).Append("\r\n");
    }

    /// <summary>Names the file after the dashboard, the tile and the range, in lower case with a hyphen for everything that isn't a letter or digit.</summary>
    /// <param name="dashboard">The dashboard's name.</param>
    /// <param name="tile">The tile's title.</param>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <param name="note">What explains the numbers, at the end of the name, because a line in the file would break programs that read it; null for nothing.</param>
    /// <returns>The file name.</returns>
    public static string Name(string dashboard, string tile, DateOnly from, DateOnly to, string? note = null)
    {
        string name = string.Create(CultureInfo.InvariantCulture, $"{dashboard} {tile} {from:yyyy-MM-dd} {to:yyyy-MM-dd} {note}");
        return $"{NotInFileName().Replace(name, "-").Trim('-').ToLowerInvariant()}.csv";
    }

    /// <summary>Writes a cell.</summary>
    /// <param name="value">Text, a number, a time, a day or null.</param>
    /// <param name="format">The column's format.</param>
    /// <param name="zone">The time zone to write times in.</param>
    /// <returns>The field.</returns>
    private static string Cell(object? value, ReportFormat format, TimeZoneInfo zone) => value switch
    {
        null => string.Empty,
        string text => Text(text),
        DateTimeOffset time => TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IFormattable number when format.Kind == ReportFormatKind.Percent => number.ToString("0.##########%", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    /// <summary>Writes text so that it stays one field and no spreadsheet takes it for a formula.</summary>
    /// <param name="value">The text, which a website visitor may have typed.</param>
    /// <returns>The field, quoted when needed.</returns>
    private static string Text(string value)
    {
        string safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? $"'{value}" : value;
        return safe.AsSpan().ContainsAny(",\"\r\n") ? $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : safe;
    }

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NotInFileName();
}
