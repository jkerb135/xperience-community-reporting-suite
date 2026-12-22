using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Reads the filters a dashboard offers: those that at least one of the tiles a person sees reads, less those the dashboard hides.</summary>
/// <param name="dashboards">Reads which filters the dashboard hides.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="choices">Reads the options a person may choose.</param>
internal sealed class DashboardFilters(ITileStore dashboards, TileFilters tileFilters, FilterChoices choices)
{
    /// <summary>Lists each filter once, in the order the tiles read them, with the options the person may choose.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="tiles">The tiles the person sees.</param>
    /// <param name="userId">The person.</param>
    /// <param name="canView">Tells whether the person may view a workspace, which a filter may use to offer them fewer options.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(int dashboardId, IEnumerable<StoredTile> tiles, int userId, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken cancellationToken)
    {
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        var context = new ReportFilterContext(userId, canView);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tiles
            .SelectMany(tileFilters.Of)
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            .Where(filter => dashboard?.Hides(filter.Identifier) != true))
        {
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken)));
        }

        return filters;
    }
}
