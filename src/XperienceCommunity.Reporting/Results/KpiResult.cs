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

    /// <summary>
    /// Gets or sets what <see cref="ReportWidget.LoadRecords"/> is given to find the records behind the figure; null when it offers none.
    /// Everyone who may list the records gets it in the browser, so it must hold nothing secret. The library sets it for data sources, and removes it
    /// for everyone else.
    /// </summary>
    public string? RecordsKey { get; init; }

    /// <summary>Gets whether a decrease is good, so the tile shows it in green and an increase in red; false by default.</summary>
    public bool LowerIsBetter { get; init; }

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => FindValueFormatProblem(Format);
}
