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

    /// <summary>Gets the identifiers of the filters the dashboard has, in the order they were added: registered ones, and ones that dimensions of the data sources offer.</summary>
    public IReadOnlyList<string> Filters { get; init; } = [];

    /// <summary>
    /// Gets whether selecting a chart item filters the dashboard also by a filter it doesn't have. Without it, a chosen value of such a filter is ignored.
    /// </summary>
    public bool FiltersByAnyItem { get; init; } = true;

    /// <summary>
    /// Gets the values the dashboard opens with, by the identifier of a filter it has; a filter that is absent opens at "All". A view's own rule for the filter
    /// comes first, and people can choose other values.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FilterValues { get; init; } = Loading.FilterList.NoValues;

    /// <summary>Gets everything about the dashboard's filters, as a draft keeps it.</summary>
    public FilterList FilterList => new(Filters, FiltersByAnyItem) { Values = FilterValues };

    /// <summary>Gives the same dashboard with other filters.</summary>
    /// <param name="list">The filters.</param>
    /// <returns>The dashboard.</returns>
    public StoredDashboard With(FilterList list) => this with { Filters = list.Identifiers, FiltersByAnyItem = list.ByAnyItem, FilterValues = list.Values };

    /// <summary>Tells whether the dashboard has a filter.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <returns>True when it is among <see cref="Filters"/>.</returns>
    public bool Has(string filterIdentifier) => Filters.Contains(filterIdentifier, StringComparer.OrdinalIgnoreCase);

    /// <summary>Finds the values the dashboard opens with in a filter.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <returns>At least one value; null when it opens at "All".</returns>
    public IReadOnlyList<string>? FindValues(string filterIdentifier) =>
        FilterValues.FirstOrDefault(values => string.Equals(values.Key, filterIdentifier, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>Tells whether people can filter the dashboard by a filter: it has the filter, or any chart item filters it.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <returns>True when a chosen value applies. What a view or tile sets applies without it.</returns>
    public bool Follows(string filterIdentifier) => FiltersByAnyItem || Has(filterIdentifier);
}
