namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads stored tiles for the tile loader.</summary>
internal interface ITileStore
{
    /// <summary>Reads one tile from the database.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tile, or null when no tile has that ID.</returns>
    Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken);
}
