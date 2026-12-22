namespace XperienceCommunity.Reporting;

/// <summary>Up to <see cref="MaxRows"/> labeled values, shown as a bar or donut chart.</summary>
/// <param name="rows">The values in display order.</param>
/// <param name="format">How the values show; not <see cref="ReportFormat.Text"/>.</param>
/// <param name="display">The chart to draw.</param>
public sealed class BreakdownResult(IReadOnlyList<ReportBreakdownRow> rows, ReportFormat format, BreakdownDisplay display = BreakdownDisplay.Bar) : ReportResult
{
    /// <summary>Most rows one result may hold.</summary>
    public const int MaxRows = 50;

    /// <summary>Gets the values in display order.</summary>
    public IReadOnlyList<ReportBreakdownRow> Rows { get; } = rows;

    /// <summary>Gets how the values show.</summary>
    public ReportFormat Format { get; } = format;

    /// <summary>Gets the chart to draw.</summary>
    public BreakdownDisplay Display { get; } = display;

    /// <summary>
    /// Gets or sets the identifier of the dashboard filter that the rows' <c>FilterValue</c> belong to; clicking an item with a value sets that
    /// filter. Null for no links. The tile shows links only while the dashboard offers the filter and the component reads it.
    /// </summary>
    public string? Filter { get; init; }

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays)
    {
        if (FindValueFormatProblem(Format) is { } formatProblem)
        {
            return formatProblem;
        }

        if (Rows is null || Rows.Count > MaxRows)
        {
            return $"A breakdown result holds at most {MaxRows} rows.";
        }

        return Rows.Any(row => row?.Label is null) ? "A breakdown row has no label." : null;
    }
}
