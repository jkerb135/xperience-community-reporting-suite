using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes stored tiles for the tile loader and the dashboard page.</summary>
internal interface ITileStore
{
    /// <summary>Reads one tile from the database.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tile, or null when no tile has that ID.</returns>
    Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken);

    /// <summary>Reads every tile of a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tiles in reading order: by row, then column.</returns>
    Task<IReadOnlyList<StoredTile>> List(int dashboardId, CancellationToken cancellationToken);

    /// <summary>Stores a new tile and marks its dashboard modified.</summary>
    /// <param name="tile">The tile; the ID in its placement is ignored.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new tile's ID.</returns>
    Task<int> Add(StoredTile tile, CancellationToken cancellationToken);

    /// <summary>Moves and resizes tiles of one dashboard in one transaction, and marks the dashboard modified.</summary>
    /// <param name="dashboardId">The dashboard the tiles belong to.</param>
    /// <param name="layout">Every tile's new place, already checked.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task SaveLayout(int dashboardId, IReadOnlyList<TilePlacement> layout, CancellationToken cancellationToken);

    /// <summary>Stores a tile's title, view and settings, and marks its dashboard modified.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="title">The title.</param>
    /// <param name="view">The view JSON; null for a widget.</param>
    /// <param name="properties">The settings or properties JSON; null when it has none.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task SaveProperties(int tileId, string title, string? view, string? properties, CancellationToken cancellationToken);

    /// <summary>Deletes a tile and marks its dashboard modified; does nothing when it no longer exists.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task Remove(int tileId, CancellationToken cancellationToken);
}
