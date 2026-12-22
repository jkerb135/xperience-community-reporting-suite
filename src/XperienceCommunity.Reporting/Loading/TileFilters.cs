using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Finds the filters a tile reads: those its data source or widget declares, less those its data source leaves out for the tile's settings.</summary>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="services">Creates the data source, to ask it.</param>
internal sealed class TileFilters(ReportRegistry registry, IServiceProvider services)
{
    /// <summary>Lists the filters a stored tile reads.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The filters; none when its data source or widget is no longer registered.</returns>
    public IReadOnlyList<ReportFilterRegistration> Of(StoredTile tile) =>
        registry.FindFor(tile) is { } component ? Of(component, tile.Properties) : [];

    /// <summary>Lists the filters whose dashboard or view value reaches a stored tile: those it reads, less those it ignores or has fixed values for.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="view">The view it is on; null for the whole dashboard.</param>
    /// <returns>The filters.</returns>
    public IEnumerable<ReportFilterRegistration> Reaching(StoredTile tile, StoredView? view) => Of(tile).Where(filter => FilterRules.Reaches(filter.Identifier, tile, view));

    /// <summary>Lists the filters a tile of a data source or widget reads with its settings.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="properties">The tile's settings JSON; null for the defaults.</param>
    /// <returns>The filters, in the order they are declared. Settings that can't be read count as reading every declared filter.</returns>
    public IReadOnlyList<ReportFilterRegistration> Of(ReportComponentRegistration component, string? properties)
    {
        if (component.Filters.Count == 0 || component.Kind != ReportComponentKind.DataSource || component.SettingsType is not { } settingsType
            || !TileSettingsJson.TryRead(properties, settingsType, out object? settings))
        {
            return component.Filters;
        }

        var source = (ReportDataSource)services.GetRequiredService(component.ComponentType);

        // The data source doesn't know the filters an extender added, so it isn't asked about them.
        return [.. component.Filters.Where(filter => component.Extenders.Any(extender => extender.Filters.Contains(filter)) || source.ReadsFilterWithSettings(filter.Identifier, settings))];
    }
}
