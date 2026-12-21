using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Reads the filters a dashboard offers: those that at least one of the tiles a person sees reads, less those the dashboard hides.</summary>
/// <param name="dashboards">Reads which filters the dashboard hides.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="services">Creates the filters, to read their options.</param>
internal sealed class DashboardFilters(ITileStore dashboards, TileFilters tileFilters, IServiceProvider services)
{
    /// <summary>Lists each filter once, in the order the tiles read them, with the options the person may choose.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="tiles">The tiles the person sees.</param>
    /// <param name="canView">Tells whether the person may view a workspace, which a filter may use to offer them fewer options.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(int dashboardId, IEnumerable<StoredTile> tiles, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken cancellationToken)
    {
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        var context = new ReportFilterContext(canView);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tiles
            .SelectMany(tileFilters.Of)
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            .Where(filter => dashboard?.Hides(filter.Identifier) != true))
        {
            var choices = await ((ReportFilter)services.GetRequiredService(filter.FilterType)).GetOptions(context, cancellationToken);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, choices));
        }

        return filters;
    }
}
