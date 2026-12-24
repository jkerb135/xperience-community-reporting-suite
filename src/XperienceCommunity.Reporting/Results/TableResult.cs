using XperienceCommunity.Reporting.Results;

namespace XperienceCommunity.Reporting;

/// <summary>Up to <see cref="MaxColumns"/> columns and <see cref="MaxRows"/> rows, shown as a table the admin user can sort.</summary>
/// <param name="columns">The columns, 1 to <see cref="MaxColumns"/>.</param>
/// <param name="rows">
/// The rows; each has one cell per column. A cell of a <see cref="ReportFormat.Text"/> column is a string; a <see cref="DateTime"/> in the
/// server's time zone, as Xperience stores it, which each user sees in their own; a <see cref="DateTimeOffset"/>, shown the same way; or a <see cref="DateOnly"/>, a day without a time. Any other cell
/// is an <see cref="int"/>, <see cref="long"/>, <see cref="decimal"/> or finite <see cref="double"/>. Any cell may be null.
/// </param>
public sealed class TableResult(IReadOnlyList<ReportTableColumn> columns, IReadOnlyList<IReadOnlyList<object?>> rows) : ReportResult
{
    /// <summary>Most columns one result may hold.</summary>
    public const int MaxColumns = 10;

    /// <summary>Most columns the extenders of a data source may add to those of its detail rows.</summary>
    internal const int MaxAddedColumns = 5;

    /// <summary>Most rows one result may hold.</summary>
    public const int MaxRows = 500;

    /// <summary>Gets the columns.</summary>
    public IReadOnlyList<ReportTableColumn> Columns { get; } = columns;

    /// <summary>Gets the rows, one cell per column.</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; } = rows;

    /// <summary>Gets how many of the columns extenders added to detail rows; they don't count toward <see cref="MaxColumns"/>.</summary>
    internal int AddedColumns { get; init; }

    /// <summary>Gives the table with every time as a moment that no longer depends on the server's time zone.</summary>
    /// <param name="serverZone">The server's time zone.</param>
    /// <returns>The table, whose times are <see cref="DateTimeOffset"/> cells; a time in the year 1, which Xperience uses for none, is null.</returns>
    internal TableResult WithOffsets(TimeZoneInfo serverZone) =>
        new(Columns, [.. Rows.Select(row => (IReadOnlyList<object?>)[.. row.Select(cell => cell is DateTime time ? time.WithOffset(serverZone) : cell)])]) { AddedColumns = AddedColumns };

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => FindProblem(MaxRows);

    /// <summary>Checks the columns, the number of rows and every cell.</summary>
    /// <param name="maxRows">The most rows allowed.</param>
    /// <returns>A description of the first problem, naming no data values; null when there is none.</returns>
    internal string? FindProblem(int maxRows)
    {
        if (Columns is not { Count: > 0 } || Columns.Count - AddedColumns > MaxColumns || Columns.Any(column => column?.Header is null || column.Format is null))
        {
            return $"A table result needs 1 to {MaxColumns} columns, each with a header and a format.";
        }

        if (Rows is null || Rows.Count > maxRows)
        {
            return $"A table result holds at most {maxRows} rows.";
        }

        foreach (var row in Rows)
        {
            if (row is null || row.Count != Columns.Count)
            {
                return "A table row doesn't have one cell per column.";
            }

            for (int index = 0; index < row.Count; index++)
            {
                if (!IsCellOf(Columns[index].Format, row[index]))
                {
                    return $"A cell of column {index + 1} doesn't match the column's format.";
                }
            }
        }

        return null;
    }

    /// <summary>Tells whether a cell value fits its column: text, a time or a day in text columns, a finite number in the others, or null anywhere.</summary>
    /// <param name="format">The column's format.</param>
    /// <param name="cell">The cell value.</param>
    /// <returns>True when the cell fits.</returns>
    private static bool IsCellOf(ReportFormat format, object? cell) => cell switch
    {
        null => true,
        string or DateTime or DateTimeOffset or DateOnly => format.Kind == ReportFormatKind.Text,
        int or long or decimal => format.Kind != ReportFormatKind.Text,

        // JSON has no NaN or infinity, so the client couldn't receive them.
        double number => format.Kind != ReportFormatKind.Text && double.IsFinite(number),
        _ => false,
    };
}
