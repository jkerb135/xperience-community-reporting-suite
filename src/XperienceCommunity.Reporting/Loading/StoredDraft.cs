namespace XperienceCommunity.Reporting.Loading;

/// <summary>One person's unsaved changes to a dashboard.</summary>
/// <param name="Original">The dashboard's tiles as they were saved when the changes began, to notice what others saved since.</param>
/// <param name="Tiles">The tiles with the changes, in reading order. A tile the dashboard doesn't have yet has a negative ID.</param>
/// <param name="LastModified">When the last change was made, in the server's time zone.</param>
internal sealed record StoredDraft(IReadOnlyList<StoredTile> Original, IReadOnlyList<StoredTile> Tiles, DateTime LastModified)
{
    /// <summary>Gets the dashboard's views as they were saved when the changes began.</summary>
    public IReadOnlyList<StoredView> OriginalViews { get; init; } = [];

    /// <summary>Gets the views with the changes, in their order. A view the dashboard doesn't have yet has a negative ID.</summary>
    public IReadOnlyList<StoredView> Views { get; init; } = [];

    /// <summary>Gets the dashboard's filters as they were saved when the changes began; null in a draft of an earlier version, which couldn't change them.</summary>
    public FilterList? OriginalFilters { get; init; }

    /// <summary>Gets the filters with the changes; null like <see cref="OriginalFilters"/>.</summary>
    public FilterList? Filters { get; init; }
}

/// <summary>The filters of a dashboard.</summary>
/// <param name="Identifiers">What <see cref="StoredDashboard.Filters"/> holds.</param>
/// <param name="ByAnyItem">What <see cref="StoredDashboard.FiltersByAnyItem"/> holds.</param>
internal sealed record FilterList(IReadOnlyList<string> Identifiers, bool ByAnyItem)
{
    /// <summary>Gets what <see cref="StoredDashboard.FilterValues"/> holds; empty in a draft of an earlier version.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Values { get; init; } = NoValues;

    /// <summary>Every filter opens at "All". One instance, so that two dashboards without values are equal.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NoValues = new Dictionary<string, IReadOnlyList<string>>();
}
