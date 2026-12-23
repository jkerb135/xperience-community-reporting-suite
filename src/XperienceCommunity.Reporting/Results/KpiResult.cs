namespace XperienceCommunity.Reporting;

/// <summary>One figure, shown big, with a comparison when there is one.</summary>
/// <param name="value">The figure for the selected range.</param>
/// <param name="previousValue">The figure to compare with, by default that of the previous period; null for no comparison.</param>
/// <param name="format">How the figures show; not <see cref="ReportFormat.Text"/>.</param>
public sealed class KpiResult(decimal value, decimal? previousValue, ReportFormat format) : ReportResult
{
    /// <summary>Gets the figure for the selected range.</summary>
    public decimal Value { get; } = value;

    /// <summary>Gets the figure compared with, which <see cref="Comparison"/> describes; null when the tile shows no comparison.</summary>
    public decimal? PreviousValue { get; } = previousValue;

    /// <summary>
    /// Gets what <see cref="PreviousValue"/> is: the previous period's figure by default, last year's, or a target greater than 0. The tile shows the
    /// change from the first two, and how much of a target is reached.
    /// </summary>
    public ReportComparison Comparison { get; init; } = ReportComparison.PreviousPeriod;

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
    internal override string? FindLimitProblem(int rangeDays) =>
        PreviousValue is not null && (Comparison == ReportComparison.None || !Enum.IsDefined(Comparison)) ? "The figure to compare with doesn't say what it is."
        : PreviousValue <= 0 && Comparison == ReportComparison.Target ? "The target isn't greater than 0."
        : FindValueFormatProblem(Format);
}
