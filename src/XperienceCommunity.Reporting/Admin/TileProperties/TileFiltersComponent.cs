using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>What a tile does with one dashboard filter, as the form sends it. A filter the tile follows has none.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="IsIgnored">Whether the tile shows all data; false when it always uses the values.</param>
/// <param name="Values">The values it always uses.</param>
internal sealed record TileFilterEntry(string Identifier, bool IsIgnored, IReadOnlyList<string> Values);

/// <summary>Gives a property the <see cref="TileFiltersComponent"/>.</summary>
internal sealed class TileFiltersComponentAttribute : FormComponentAttribute;

/// <summary>What the page tells the field.</summary>
internal sealed class TileFiltersProperties : FormComponentProperties
{
    /// <summary>Gets or sets the filters to list, with the values the signed-in user may choose. The rule of each names the values the tile has.</summary>
    public IReadOnlyList<DashboardFilter> Filters { get; set; } = [];
}

/// <summary>What the browser gets.</summary>
internal sealed class TileFiltersClientProperties : FormComponentClientProperties<IEnumerable<TileFilterEntry>>
{
    /// <summary>Gets or sets the filters, as in <see cref="TileFiltersProperties.Filters"/>.</summary>
    public IReadOnlyList<DashboardFilter> Filters { get; set; } = [];
}

/// <summary>
/// The form field that tells what a tile does with each dashboard filter: a section for each, with a choice between following the dashboard, ignoring the
/// filter and always using some values. One field for all of them, because how many there are depends on the data source.
/// </summary>
[ComponentAttribute(typeof(TileFiltersComponentAttribute))]
internal sealed class TileFiltersComponent : FormComponent<TileFiltersProperties, TileFiltersClientProperties, IEnumerable<TileFilterEntry>>
{
    /// <inheritdoc />
    public override string ClientComponentName => "@xperience-community/reporting/TileFilters";

    /// <summary>Adds the filters and their values.</summary>
    /// <param name="clientProperties">What the browser gets.</param>
    protected override async Task ConfigureClientProperties(TileFiltersClientProperties clientProperties)
    {
        await base.ConfigureClientProperties(clientProperties);
        clientProperties.Filters = Properties.Filters;
    }
}
