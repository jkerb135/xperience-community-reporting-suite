using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads stored tiles through Kentico's info provider.</summary>
/// <param name="tiles">The tile provider.</param>
internal sealed class TileStore(IInfoProvider<TileInfo> tiles) : ITileStore
{
    /// <inheritdoc />
    public async Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken) =>
        await tiles.GetAsync(tileId, cancellationToken) is { } tile
            ? new StoredTile(tile.TileDashboardID, (ReportComponentKind)tile.TileKind, tile.TileComponentIdentifier, tile.TileView, tile.TileProperties)
            : null;
}
