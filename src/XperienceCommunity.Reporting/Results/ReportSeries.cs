namespace XperienceCommunity.Reporting;

/// <summary>One named line of a <see cref="SeriesResult"/>.</summary>
/// <param name="Name">The legend text; plain text.</param>
/// <param name="Points">The daily values; days without a point show as gaps.</param>
/// <param name="FilterValue">The value of the result's <see cref="SeriesResult.Filter"/> that clicking this line sets; null for no link.</param>
public sealed record ReportSeries(string Name, IReadOnlyList<ReportPoint> Points, string? FilterValue = null)
{
    /// <summary>Gets whether the line adds up everything the chart doesn't show on its own, which draws it in grey. The library sets it for its "Other" line.</summary>
    public bool IsOther { get; init; }
}
