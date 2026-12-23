namespace XperienceCommunity.Reporting;

/// <summary>One bar or column of a <see cref="GroupedResult"/>, or one group of them when its parts stand side by side.</summary>
/// <param name="Label">The label; plain text.</param>
/// <param name="FilterValue">The value of the result's <see cref="GroupedResult.Filter"/> that clicking a part of this category sets; null for no link.</param>
public sealed record ReportCategory(string Label, string? FilterValue = null)
{
    /// <summary>
    /// Gets or sets the first day of the period this category stands for, for days, weeks or months: a Monday for a week, the first for a month. The
    /// chart then names it by its date in the person's language instead of by <see cref="Label"/>, and keeps a gap for a period without a category.
    /// Set <see cref="GroupedResult.Grain"/> too, and give the categories in date order. Null for other categories.
    /// </summary>
    public DateOnly? Day { get; init; }

    /// <summary>Gets whether the category adds up everything the chart doesn't show on its own. The library sets it for its "Other" category.</summary>
    public bool IsOther { get; init; }
}
