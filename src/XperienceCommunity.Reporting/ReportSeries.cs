namespace XperienceCommunity.Reporting;

/// <summary>One named line of a <see cref="SeriesResult"/>.</summary>
/// <param name="Name">The legend text; plain text.</param>
/// <param name="Points">The daily values; days without a point show as gaps.</param>
/// <param name="FilterValue">The value of the result's <see cref="SeriesResult.Filter"/> that clicking this line sets; null for no link.</param>
public sealed record ReportSeries(string Name, IReadOnlyList<ReportPoint> Points, string? FilterValue = null);
