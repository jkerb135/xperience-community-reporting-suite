using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting;

/// <summary>A dashboard to create in code with <see cref="DashboardProvisioner"/>.</summary>
/// <param name="CodeName">The code name that identifies the dashboard, for example "Acme.Marketing"; a dashboard that already has it is never changed.</param>
/// <param name="DisplayName">The name shown to admin users; required, at most <see cref="DashboardInfo.DisplayNameMaxLength"/> characters.</param>
/// <param name="Tiles">The tiles; may be empty.</param>
public sealed record DashboardDefinition(string CodeName, string DisplayName, IReadOnlyList<TileDefinition> Tiles)
{
    /// <summary>Gets the date range, in days, the dashboard opens with: 7, 30 or 90.</summary>
    public int DefaultRangeDays { get; init; } = DashboardInfo.DefaultRangeDays;

    /// <summary>
    /// Gets the code name of the workspace the dashboard belongs to: only users who can view that workspace in Content hub or in Forms can open
    /// it. Null or empty shares it with everyone who can open the Dashboards application.
    /// </summary>
    public string? Workspace { get; init; }

    /// <summary>
    /// Gets the identifiers of filters to add to the dashboard, as an editor does under Extra filters on its General page. Each must be one that a
    /// dimension of a data source offers with <c>OffersFilter</c>. The filters that data sources and widgets declare are there without it.
    /// </summary>
    public IReadOnlyList<string> AddedFilters { get; init; } = [];

    /// <summary>
    /// Gets whether only administrators can see the new dashboard, until someone chooses roles and users on its General page. False, the default,
    /// shows the totals of its tiles to everyone who can open it, also those of data they can't view themselves.
    /// </summary>
    public bool IsRestricted { get; init; }

    /// <summary>Gets the IDs of the users who can see a restricted dashboard besides administrators; none by default.</summary>
    internal IReadOnlyList<int> Users { get; init; } = [];
}
