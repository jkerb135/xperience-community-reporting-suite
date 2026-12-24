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
    /// Gets the identifiers of the filters people can choose on the dashboard, in the order they are offered; none by default. Each is a registered
    /// filter, such as <see cref="ReportingFilters.Country"/>, or one that a dimension of a data source offers with <c>OffersFilter</c>. One that no tile
    /// reads is shown once a tile does.
    /// </summary>
    public IReadOnlyList<string> Filters { get; init; } = [];

    /// <summary>
    /// Gets the values the dashboard opens with, by the identifier of a filter in <see cref="Filters"/>, such as
    /// <c>[ReportingFilters.Country] = ["DE"]</c>; none by default, so every filter opens at "All". People can choose other values, and a view's own setting for the
    /// filter comes first. The values aren't checked against the filter's choices.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FilterValues { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// Gets whether selecting a chart item filters the other tiles also by a filter the dashboard doesn't have. True by default; false lets only
    /// <see cref="Filters"/> filter it.
    /// </summary>
    public bool FilterByAnyItem { get; init; } = true;

    /// <summary>
    /// Gets whether only administrators can see the new dashboard, until someone chooses roles and users on its General page. False, the default,
    /// shows the totals of its tiles to everyone who can open it, also those of data they can't view themselves.
    /// </summary>
    public bool IsRestricted { get; init; }

    /// <summary>Gets the IDs of the users who can see a restricted dashboard besides administrators; none by default.</summary>
    internal IReadOnlyList<int> Users { get; init; } = [];
}
