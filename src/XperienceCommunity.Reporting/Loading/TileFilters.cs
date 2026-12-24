using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Finds the filters a tile reads: those its data source or widget declares and those its dimensions offer, less those its data source leaves out for the
/// tile's settings. Whether the dashboard has a filter doesn't matter here: a view's lock and a tile's fixed values work without it.
/// </summary>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="services">Creates the data source, to ask it.</param>
internal sealed class TileFilters(ReportRegistry registry, IServiceProvider services)
{
    /// <summary>Lists the filters a stored tile reads.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">Its dashboard, which gives the filters of dimensions their choices; null when it is gone.</param>
    /// <returns>The filters; none when its data source or widget is no longer registered.</returns>
    public IReadOnlyList<ReportFilterRegistration> Of(StoredTile tile, StoredDashboard? dashboard) =>
        registry.FindFor(tile) is { } component ? Of(component, tile.Properties, dashboard) : [];

    /// <summary>Lists the filters the dimensions of a stored tile offer.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The filters; none when its data source is no longer registered.</returns>
    public IReadOnlyList<ReportFilterRegistration> OfferedBy(StoredTile tile) =>
        registry.FindFor(tile) is { } component ? Read(component, tile.Properties, component.OfferedFilters) : [];

    /// <summary>
    /// Lists the filters of a stored tile that an editor can set rules for: registered ones, those people can filter the dashboard by, and those with a
    /// rule already.
    /// </summary>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">Its dashboard; null when it is gone.</param>
    /// <param name="ruled">Tells whether something has a rule for a filter, by its identifier.</param>
    /// <returns>The filters.</returns>
    public IEnumerable<ReportFilterRegistration> Settable(StoredTile tile, StoredDashboard? dashboard, Func<string, bool> ruled) =>
        Of(tile, dashboard).Where(filter => filter.DashboardId == 0 || dashboard!.Follows(filter.Identifier) || ruled(filter.Identifier));

    /// <summary>Lists the filters whose dashboard or view value reaches a stored tile: those it reads, less those it ignores or has fixed values for.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">Its dashboard; null when it is gone.</param>
    /// <param name="view">The view it is on; null for the whole dashboard.</param>
    /// <returns>The filters.</returns>
    public IEnumerable<ReportFilterRegistration> Reaching(StoredTile tile, StoredDashboard? dashboard, StoredView? view) => Of(tile, dashboard).Where(filter => FilterRules.Reaches(filter.Identifier, tile, view));

    /// <summary>Lists the filters a tile of a data source or widget reads with its settings.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="properties">The tile's settings JSON; null for the defaults.</param>
    /// <param name="dashboard">The tile's dashboard; null for the declared filters only.</param>
    /// <returns>The filters, in the order they are declared. Settings that can't be read count as reading every one.</returns>
    public IReadOnlyList<ReportFilterRegistration> Of(ReportComponentRegistration component, string? properties, StoredDashboard? dashboard) =>
        Read(component, properties, component.FiltersOn(dashboard));

    /// <summary>Leaves out the filters a data source doesn't read with a tile's settings.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="properties">The tile's settings JSON; null for the defaults.</param>
    /// <param name="filters">Filters of the data source or widget.</param>
    /// <returns>Those the tile reads.</returns>
    private IReadOnlyList<ReportFilterRegistration> Read(ReportComponentRegistration component, string? properties, IReadOnlyList<ReportFilterRegistration> filters)
    {
        if (filters.Count == 0 || component.Kind != ReportComponentKind.DataSource || component.SettingsType is not { } settingsType
            || !TileSettingsJson.TryRead(properties, settingsType, out object? settings))
        {
            return filters;
        }

        var source = (ReportDataSource)services.GetRequiredService(component.ComponentType);

        // The data source doesn't know the filters an extender added, so it isn't asked about them.
        return [.. filters.Where(filter => component.Extenders.Any(extender => extender.Filters.Contains(filter))
            || component.Schema?.FindOffered(filter.Identifier)?.IsAdded == true || source.ReadsFilterWithSettings(filter.Identifier, settings))];
    }
}
