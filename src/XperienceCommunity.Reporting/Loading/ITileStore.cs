using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes stored tiles for the tile loader and the dashboard page, and reads, creates and replaces whole dashboards.</summary>
internal interface ITileStore
{
    /// <summary>Finds a dashboard by its code name, ignoring case.</summary>
    /// <param name="codeName">The code name.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard, or null when no dashboard has that code name.</returns>
    Task<StoredDashboard?> FindDashboard(string codeName, CancellationToken cancellationToken);

    /// <summary>Finds a dashboard by its ID, whoever may open it.</summary>
    /// <param name="dashboardId">The ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard, or null when no dashboard has that ID.</returns>
    Task<StoredDashboard?> FindDashboard(int dashboardId, CancellationToken cancellationToken);

    /// <summary>Reads every workspace of the site.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces by display name.</returns>
    Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken);

    /// <summary>Reads every dashboard and counts its tiles.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name, each with its number of tiles.</returns>
    Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> ListDashboards(CancellationToken cancellationToken);

    /// <summary>Stores a new dashboard with its tiles in one transaction.</summary>
    /// <param name="dashboard">The dashboard, with a code name no dashboard has yet; its ID is ignored.</param>
    /// <param name="newTiles">The tiles, already checked; the dashboard ID and the ID in the placement of each are ignored.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new dashboard's ID.</returns>
    Task<int> AddDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken);

    /// <summary>Replaces a dashboard's display name, default range, workspace and all its tiles in one transaction; its code name stays.</summary>
    /// <param name="dashboard">The dashboard, with the ID of the one to replace; its code name is ignored.</param>
    /// <param name="newTiles">The tiles, already checked; the dashboard ID and the ID in the placement of each are ignored.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="InvalidOperationException">When the dashboard no longer exists.</exception>
    Task ReplaceDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken);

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

    /// <summary>Stores a tile's title, description, view and settings, and marks its dashboard modified.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="title">The title.</param>
    /// <param name="description">The text under the title; null for none.</param>
    /// <param name="view">The view JSON; null for a widget.</param>
    /// <param name="properties">The settings or properties JSON; null when it has none.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task SaveProperties(int tileId, string title, string? description, string? view, string? properties, CancellationToken cancellationToken);

    /// <summary>Deletes a tile and marks its dashboard modified; does nothing when it no longer exists.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task Remove(int tileId, CancellationToken cancellationToken);
}
