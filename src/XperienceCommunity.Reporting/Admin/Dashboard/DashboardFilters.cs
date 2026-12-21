using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Reads the filters a dashboard offers: those that at least one of the tiles a person sees uses.</summary>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="services">Creates the filters, to read their options.</param>
internal sealed class DashboardFilters(ReportRegistry registry, IServiceProvider services)
{
    /// <summary>Lists each filter once, in the order the tiles declare them.</summary>
    /// <param name="tiles">The tiles the person sees.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(IEnumerable<StoredTile> tiles, CancellationToken cancellationToken)
    {
        var filters = new List<DashboardFilter>();
        foreach (var filter in tiles
            .SelectMany(tile => registry.FindComponent(tile.ComponentIdentifier)?.Filters ?? [])
            .DistinctBy(filter => filter.Identifier))
        {
            var choices = await ((ReportFilter)services.GetRequiredService(filter.FilterType)).GetOptions(cancellationToken);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, choices));
        }

        return filters;
    }
}
