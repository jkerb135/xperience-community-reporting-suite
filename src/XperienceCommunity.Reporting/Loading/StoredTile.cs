using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>The columns of a stored tile that loading, listing and editing it read.</summary>
/// <param name="DashboardId">The ID of the dashboard the tile belongs to.</param>
/// <param name="Kind">Whether the tile shows a data source or a widget.</param>
/// <param name="ComponentIdentifier">The identifier of the tile's data source or widget, which may no longer be registered.</param>
/// <param name="View">A data source tile's view JSON; null or empty for a widget or a tile never configured.</param>
/// <param name="Properties">The settings or properties JSON; null or empty when the tile was never configured.</param>
internal sealed record StoredTile(int DashboardId, ReportComponentKind Kind, string ComponentIdentifier, string? View, string? Properties)
{
    /// <summary>Gets the tile's title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Gets the plain text shown under the title; null for none.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the JSON of the tile's rules for dashboard filters; null when it follows all of them.</summary>
    public string? Filters { get; init; }

    /// <summary>Gets the tile's ID and place on the grid.</summary>
    public TilePlacement Placement { get; init; } = new(0, 0, 0, 1, 1);

    /// <summary>Gets when the tile was last saved, in the server's time zone.</summary>
    public DateTime LastModified { get; init; }

    /// <summary>Finds the tile's rule for a filter.</summary>
    /// <param name="identifier">The filter's identifier; its case doesn't matter.</param>
    /// <returns>The rule; null when the tile follows the dashboard.</returns>
    public TileFilterRule? FindFilter(string identifier) => FilterRules.Read(Filters).GetValueOrDefault(identifier);

    /// <summary>Tells whether two tiles show the same data in the same way, whatever their titles and places.</summary>
    /// <param name="other">The other tile.</param>
    /// <returns>True when they do.</returns>
    public bool HasSameData(StoredTile other) =>
        (Kind, ComponentIdentifier, View, Properties, Filters) == (other.Kind, other.ComponentIdentifier, other.View, other.Properties, other.Filters);
}
