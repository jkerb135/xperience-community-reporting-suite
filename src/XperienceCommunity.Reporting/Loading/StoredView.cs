using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>A selection of a dashboard's tiles for some people, in an arrangement of its own.</summary>
/// <param name="Id">The view's ID; negative for one that isn't saved yet.</param>
/// <param name="Name">The name its people see when they have more than one.</param>
/// <param name="Places">The tiles it shows, by the ID in each place, and where.</param>
/// <param name="Roles">The IDs of the roles it is for. A role that no longer exists has no effect.</param>
/// <param name="Users">The IDs of the users it is for. A user who no longer exists has no effect.</param>
internal sealed record StoredView(int Id, string Name, IReadOnlyList<TilePlacement> Places, IReadOnlyList<int> Roles, IReadOnlyList<int> Users)
{
    /// <summary>Tells whether the view is for a person, by name or through a role.</summary>
    /// <param name="userId">The person's ID.</param>
    /// <param name="roles">The IDs of the person's roles.</param>
    /// <returns>True when it is; never for a view without people.</returns>
    public bool IsFor(int userId, IReadOnlyCollection<int> roles) => Users.Contains(userId) || Roles.Any(roles.Contains);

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
