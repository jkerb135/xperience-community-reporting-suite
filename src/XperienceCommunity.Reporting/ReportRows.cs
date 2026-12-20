namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source's answer to a <see cref="ReportQuery"/>: exactly the query's <see cref="ReportQuery.ResultColumns"/>, in that order, and at most
/// <see cref="ReportQuery.Limit"/> rows. Any other answer is refused and the tile shows an error.
/// </summary>
/// <param name="columns">The identifiers of the columns.</param>
/// <param name="rows">The rows, one value per column. Group values are text, numbers, Booleans or dates; measure values are numbers; any value may be null.</param>
public sealed class ReportRows(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<object?>> rows)
{
    /// <summary>Gets the identifiers of the columns.</summary>
    public IReadOnlyList<string> Columns { get; } = columns;

    /// <summary>Gets the rows, one value per column.</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; } = rows;
}
