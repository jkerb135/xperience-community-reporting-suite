namespace XperienceCommunity.Reporting;

/// <summary>1 to <see cref="MaxSeries"/> named series of daily values, shown as a line chart by day.</summary>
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
