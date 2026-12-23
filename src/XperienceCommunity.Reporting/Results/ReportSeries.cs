namespace XperienceCommunity.Reporting;

/// <summary>One named line of a <see cref="SeriesResult"/>.</summary>
/// <param name="Name">The legend text; plain text.</param>
/// <param name="Points">The daily values; days without a point show as gaps.</param>
/// <param name="FilterValue">The value of the result's <see cref="SeriesResult.Filter"/> that clicking this line sets; null for no link.</param>
public sealed record ReportSeries(string Name, IReadOnlyList<ReportPoint> Points, string? FilterValue = null)
{
    /// <summary>
    /// Gets or sets what <see cref="ReportWidget.LoadRecords"/> is given to find the records behind a point of this line; null when it offers none. For a point, the range
    /// of the context it is given is the point's period.
    /// Everyone who may list the records gets it in the browser, so it must hold nothing secret. The library sets it for data sources, and removes it
    /// for everyone else.
    /// </summary>
    public string? RecordsKey { get; init; }

    /// <summary>Gets whether the line adds up everything the chart doesn't show on its own, which draws it in grey. The library sets it for its "Other" line.</summary>
    public bool IsOther { get; init; }
}
