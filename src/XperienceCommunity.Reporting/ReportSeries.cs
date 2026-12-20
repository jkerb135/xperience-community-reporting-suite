namespace XperienceCommunity.Reporting;

/// <summary>One named line of a <see cref="SeriesResult"/>.</summary>
/// <param name="Name">The legend text; plain text.</param>
/// <param name="Points">The daily values; days without a point show as gaps.</param>
public sealed record ReportSeries(string Name, IReadOnlyList<ReportPoint> Points);
