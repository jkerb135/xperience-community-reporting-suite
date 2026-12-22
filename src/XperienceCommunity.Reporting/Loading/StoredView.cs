using System.Text.Json.Serialization;

using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>A selection of a dashboard's tiles for some people, in an arrangement of its own.</summary>
/// <param name="Id">The view's ID; negative for one that isn't saved yet.</param>
/// <param name="Name">The name its people see when they have more than one.</param>
/// <param name="Places">The tiles it shows, by the ID in each place, and where.</param>
/// <param name="Roles">The IDs of the roles that can see it; empty when it isn't restricted.</param>
/// <param name="Users">The IDs of the users who can see it; empty when it isn't restricted.</param>
/// <param name="IsRestricted">Whether only the roles and users can see it.</param>
internal sealed record StoredView(int Id, string Name, IReadOnlyList<TilePlacement> Places, IReadOnlyList<int> Roles, IReadOnlyList<int> Users, bool IsRestricted = true)
{
    /// <summary>Gets who can see it.</summary>
    [JsonIgnore]
    public SheetAudience Audience => new(IsRestricted, Roles, Users);

    /// <summary>Gets its rules for dashboard filters by filter identifier; a filter without one is open.</summary>
    public IReadOnlyDictionary<string, ViewFilterRule> Filters { get; init; } = new Dictionary<string, ViewFilterRule>();

    /// <summary>Finds its rule for a filter.</summary>
    /// <param name="identifier">The filter's identifier; its case doesn't matter.</param>
    /// <returns>The rule; null when the filter is open.</returns>
    public ViewFilterRule? FindFilter(string identifier) =>
        Filters.FirstOrDefault(filter => string.Equals(filter.Key, identifier, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>Tells whether the view shows a tile.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <returns>True when it does.</returns>
    public bool Shows(int tileId) => Places.Any(place => place.TileId == tileId);

    /// <summary>Puts the tiles of a view where it has them.</summary>
    /// <param name="tiles">Every tile of the dashboard, in reading order.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <returns>The view's tiles with its places, in its reading order; every tile as it is for the whole dashboard.</returns>
    public static IReadOnlyList<StoredTile> Arrange(IReadOnlyList<StoredTile> tiles, StoredView? view) =>
        view is null
            ? tiles
            : [.. view.Places
                .Join(tiles, place => place.TileId, tile => tile.Placement.TileId, (place, tile) => tile with { Placement = place })
                .OrderBy(tile => tile.Placement.Y)
                .ThenBy(tile => tile.Placement.X)];
}
