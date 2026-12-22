namespace XperienceCommunity.Reporting;

/// <summary>1 to <see cref="MaxSeries"/> named series of values over time, shown as a line chart by day, week or month.</summary>
/// <param name="series">The series; each has at most one point per day of the range.</param>
/// <param name="format">How the values show; not <see cref="ReportFormat.Text"/>.</param>
public sealed class SeriesResult(IReadOnlyList<ReportSeries> series, ReportFormat format) : ReportResult
{
    /// <summary>Most series one result may hold.</summary>
    public const int MaxSeries = 6;

    /// <summary>Gets the series.</summary>
    public IReadOnlyList<ReportSeries> Series { get; } = series;

    /// <summary>Gets how the values show.</summary>
    public ReportFormat Format { get; } = format;

    /// <summary>
    /// Gets or sets the period each point stands for; a day by default. A week's point has the date of its Monday and a month's the date of its
    /// first day. The chart joins only points of neighboring periods, so set it when the points aren't daily.
    /// </summary>
    public ReportGrain Grain { get; init; }

    /// <summary>
    /// Gets or sets the identifier of the dashboard filter that the series' <c>FilterValue</c> belong to; clicking an item with a value sets that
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

        if (Series is not { Count: > 0 and <= MaxSeries })
        {
            return $"A series result needs 1 to {MaxSeries} series.";
        }

        // A daily series has at most one point per day of the range.
        return Series.Any(item => item?.Name is null || item.Points is null || item.Points.Count > rangeDays)
            ? "A series has no name, no points, or more points than the range has days."
            : null;
    }
}
