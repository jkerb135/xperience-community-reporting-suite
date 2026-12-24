namespace XperienceCommunity.Reporting;

/// <summary>One labeled value of a <see cref="BreakdownResult"/>.</summary>
/// <param name="Label">The bar or slice label; plain text.</param>
/// <param name="Value">The value.</param>
/// <param name="FilterValue">The value of the result's <see cref="BreakdownResult.Filter"/> that clicking this bar or slice sets; null for no link.</param>
/// <param name="CountryCode">The ISO 3166-1 two-letter code of the country a <see cref="BreakdownDisplay.Map"/> shades for this row; null for a row listed under the map.</param>
public sealed record ReportBreakdownRow(string Label, decimal Value, string? FilterValue = null, string? CountryCode = null)
{
    /// <summary>
    /// Gets or sets what <see cref="ReportWidget.LoadRecords"/> is given to find the records behind this bar, slice, step or country; null when it offers none.
    /// Everyone who may list the records gets it in the browser, so it must hold nothing secret. The library sets it for data sources, and removes it
    /// for everyone else.
    /// </summary>
    public string? RecordsKey { get; init; }

    /// <summary>
    /// Gets or sets the first day of the period this row stands for, for rows that are days, weeks or months: a Monday for a week, the first for a
    /// month. The chart then names the row by its date in the person's language instead of by <see cref="Label"/>, and bars and columns keep a gap
    /// for a period without a row. Set <see cref="BreakdownResult.Grain"/> too, and give the rows in date order. Null for other rows.
    /// </summary>
    public DateOnly? Day { get; init; }

    /// <summary>Gets whether the row adds up everything the chart doesn't show on its own, which draws it in grey. The library sets it for its "Other" row.</summary>
    public bool IsOther { get; init; }
}
