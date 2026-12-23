namespace XperienceCommunity.Reporting;

/// <summary>One part of every bar or column of a <see cref="GroupedResult"/>, with one color and one entry in the legend.</summary>
/// <param name="Name">The legend text; plain text.</param>
/// <param name="Values">The part's value in each category, in the order of the categories; null where it has none.</param>
/// <param name="FilterValue">The value of the result's <see cref="GroupedResult.PartFilter"/> that clicking the legend entry sets; null for no link.</param>
public sealed record ReportPart(string Name, IReadOnlyList<decimal?> Values, string? FilterValue = null)
{
    /// <summary>
    /// Gets or sets what <see cref="ReportWidget.LoadRecords"/> is given to find the records behind this part of each category, in the order of the
    /// categories; null, or null for one category, when there are none to show.
    /// Everyone who may list the records gets it in the browser, so it must hold nothing secret. The library sets it for data sources, and removes it
    /// for everyone else.
    /// </summary>
    public IReadOnlyList<string?>? RecordsKeys { get; init; }

    /// <summary>Gets whether the part adds up everything the chart doesn't show on its own, which draws it in grey. The library sets it for its "Other" part.</summary>
    public bool IsOther { get; init; }
}
