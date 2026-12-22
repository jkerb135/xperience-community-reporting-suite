using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Reads the filters a dashboard offers: those that reach at least one of the tiles a person sees, less those the dashboard hides and the view doesn't lock.</summary>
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
    /// <param name="view">The view the person sees, whose rules the filters get; null for the whole dashboard, or to leave the rules out.</param>
    /// <param name="withHidden">Whether to list the filters the dashboard hides, marked, and those every tile ignores too, for someone who sets the rules of a view.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(int dashboardId, IEnumerable<StoredTile> tiles, int userId, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken cancellationToken, StoredView? view = null, bool withHidden = false)
    {
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        var context = new ReportFilterContext(userId, canView);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tiles
            // A lock reaches also the tiles that ignore the filter, so whoever sets the rules of a view gets those filters too.
            .SelectMany(tile => withHidden ? tileFilters.Of(tile) : tileFilters.Reaching(tile, view))
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            // A lock narrows the numbers also when the dashboard hides the filter, so people are told.
            .Where(filter => withHidden || dashboard?.Hides(filter.Identifier) != true || view?.FindFilter(filter.Identifier)?.Mode == ViewFilterMode.Locked))
        {
            var rule = view?.FindFilter(filter.Identifier);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken),
                rule is null ? null : new DashboardFilterRule(rule.Mode == ViewFilterMode.Locked, await choices.Name(filter, rule.Values, context, cancellationToken)),
                dashboard?.Hides(filter.Identifier) == true));
        }

        return filters;
    }
}
