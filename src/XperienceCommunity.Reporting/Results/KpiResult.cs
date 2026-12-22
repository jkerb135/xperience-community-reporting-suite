namespace XperienceCommunity.Reporting;

/// <summary>One figure, shown big with its change against the previous period.</summary>
/// <param name="value">The figure for the selected range.</param>
/// <param name="previousValue">The figure for the previous period; null to show no change.</param>
/// <param name="format">How the figures show; not <see cref="ReportFormat.Text"/>.</param>
public sealed class KpiResult(decimal value, decimal? previousValue, ReportFormat format) : ReportResult
{
    /// <summary>Gets the figure for the selected range.</summary>
    public decimal Value { get; } = value;

    /// <summary>Gets the figure for the previous period; null when the tile shows no change.</summary>
    public decimal? PreviousValue { get; } = previousValue;

    /// <summary>Gets how the figures show.</summary>
    public ReportFormat Format { get; } = format;

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => FindValueFormatProblem(Format);
}
