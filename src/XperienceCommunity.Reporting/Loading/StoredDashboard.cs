namespace XperienceCommunity.Reporting.Loading;

/// <summary>A stored dashboard without its tiles.</summary>
/// <param name="Id">The dashboard's ID.</param>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
/// <param name="DefaultRangeDays">The date range, in days, the dashboard opens with.</param>
/// <param name="WorkspaceId">The workspace it belongs to; null when it is shared with everyone who can open the application.</param>
internal sealed record StoredDashboard(int Id, string CodeName, string DisplayName, int DefaultRangeDays, int? WorkspaceId = null)
{
    /// <summary>Gets who can see the whole dashboard; each view has its own.</summary>
    public SheetAudience Audience { get; init; } = SheetAudience.Everyone;

    /// <summary>Gets the identifiers of the filters the dashboard doesn't offer; its tiles load as for "All".</summary>
    public IReadOnlyList<string> HiddenFilters { get; init; } = [];

    /// <summary>Gets the identifiers of the filters editors added, of those that dimensions of the data sources offer.</summary>
    public IReadOnlyList<string> AddedFilters { get; init; } = [];

    /// <summary>Tells whether editors added a filter.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <returns>True when they did.</returns>
    public bool Adds(string filterIdentifier) => AddedFilters.Contains(filterIdentifier, StringComparer.OrdinalIgnoreCase);

    /// <summary>Tells whether the dashboard hides a filter.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <returns>True when it isn't offered.</returns>
    public bool Hides(string filterIdentifier) => HiddenFilters.Contains(filterIdentifier, StringComparer.OrdinalIgnoreCase);
}
