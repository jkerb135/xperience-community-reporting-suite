using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>The dashboard filters a tile of <typeparamref name="TComponent"/> can ignore: those it declares. The form picks the closed type at run time.</summary>
/// <typeparam name="TComponent">The type of the data source or widget; one that isn't registered offers nothing.</typeparam>
/// <param name="registry">The registered data sources and widgets.</param>
internal sealed class TileFilterOptions<TComponent>(ReportRegistry registry)
    : FixedOptions(registry.FiltersOf(typeof(TComponent)).Select(filter => (filter.Identifier, filter.DisplayName)));
