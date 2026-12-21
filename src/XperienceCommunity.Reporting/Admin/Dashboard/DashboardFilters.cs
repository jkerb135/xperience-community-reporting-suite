using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Reads the filters of a dashboard: those that at least one of its tiles uses.</summary>
/// <param name="tiles">Reads the tiles.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="services">Creates the filters, to read their options.</param>
internal sealed class DashboardFilters(ITileStore tiles, ReportRegistry registry, IServiceProvider services)
{
    /// <summary>Lists each filter once, in the order the tiles declare them.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(int dashboardId, CancellationToken cancellationToken)
    {
        var filters = new List<DashboardFilter>();
        foreach (var filter in (await tiles.List(dashboardId, cancellationToken))
            .SelectMany(tile => registry.FindComponent(tile.ComponentIdentifier)?.Filters ?? [])
            .DistinctBy(filter => filter.Identifier))
        {
            var choices = await ((ReportFilter)services.GetRequiredService(filter.FilterType)).GetOptions(cancellationToken);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, choices));
        }

        return filters;
    }
}
