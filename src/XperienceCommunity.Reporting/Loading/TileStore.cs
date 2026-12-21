using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes stored tiles, and creates dashboards, through Kentico's info providers.</summary>
/// <param name="tiles">The tile provider.</param>
/// <param name="dashboards">The dashboard provider; saving a dashboard updates its last-modified time.</param>
internal sealed class TileStore(IInfoProvider<TileInfo> tiles, IInfoProvider<DashboardInfo> dashboards) : ITileStore
{
    /// <inheritdoc />
    public async Task<int?> FindDashboard(string codeName, CancellationToken cancellationToken) =>
        (await dashboards.Get()
            .WhereEquals(nameof(DashboardInfo.DashboardName), codeName)
            .TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .FirstOrDefault()?.DashboardID;

    /// <inheritdoc />
    public async Task<int> AddDashboard(string codeName, string displayName, int defaultRangeDays, IReadOnlyList<StoredTile> newTiles,
        CancellationToken cancellationToken)
    {
        var dashboard = new DashboardInfo
        {
            DashboardName = codeName,
            DashboardDisplayName = displayName,
            DashboardDefaultRangeDays = defaultRangeDays,
        };
        using var scope = new CMSTransactionScope();
        await dashboards.SetAsync(dashboard, cancellationToken);
        foreach (var tile in newTiles)
        {
            await Insert(tile with { DashboardId = dashboard.DashboardID }, cancellationToken);
        }

        scope.Commit();
        return dashboard.DashboardID;
    }

    /// <inheritdoc />
    public async Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken) =>
        await tiles.GetAsync(tileId, cancellationToken) is { } tile ? ToStored(tile) : null;

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredTile>> List(int dashboardId, CancellationToken cancellationToken) =>
        [.. (await tiles.Get()
            .WhereEquals(nameof(TileInfo.TileDashboardID), dashboardId)
            .OrderBy(nameof(TileInfo.TileY), nameof(TileInfo.TileX))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(ToStored)];

    /// <inheritdoc />
    public async Task<int> Add(StoredTile tile, CancellationToken cancellationToken)
    {
        using var scope = new CMSTransactionScope();
        var tileId = await Insert(tile, cancellationToken);
        await Touch(tile.DashboardId, cancellationToken);
        scope.Commit();
        return tileId;
    }

    /// <inheritdoc />
    public async Task SaveLayout(int dashboardId, IReadOnlyList<TilePlacement> layout, CancellationToken cancellationToken)
    {
        var places = layout.ToDictionary(place => place.TileId);
        using var scope = new CMSTransactionScope();
        foreach (var tile in await tiles.Get().WhereEquals(nameof(TileInfo.TileDashboardID), dashboardId).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
        {
            // Unchanged tiles aren't written, so their last-modified time keeps telling when their settings changed.
            if (places.TryGetValue(tile.TileID, out var place)
                && (tile.TileX, tile.TileY, tile.TileWidth, tile.TileHeight) != (place.X, place.Y, place.Width, place.Height))
            {
                (tile.TileX, tile.TileY, tile.TileWidth, tile.TileHeight) = (place.X, place.Y, place.Width, place.Height);
                await tiles.SetAsync(tile, cancellationToken);
            }
        }

        await Touch(dashboardId, cancellationToken);
        scope.Commit();
    }

    /// <inheritdoc />
    public async Task SaveProperties(int tileId, string title, string? description, string? view, string? properties, CancellationToken cancellationToken)
    {
        if (await tiles.GetAsync(tileId, cancellationToken) is not { } tile)
        {
            return;
        }

        tile.TileTitle = title;
        tile.TileDescription = description;
        tile.TileView = view;
        tile.TileProperties = properties;
        using var scope = new CMSTransactionScope();
        await tiles.SetAsync(tile, cancellationToken);
        await Touch(tile.TileDashboardID, cancellationToken);
        scope.Commit();
    }

    /// <inheritdoc />
    public async Task Remove(int tileId, CancellationToken cancellationToken)
    {
        if (await tiles.GetAsync(tileId, cancellationToken) is not { } tile)
        {
            return;
        }

        using var scope = new CMSTransactionScope();
        await tiles.DeleteAsync(tile, cancellationToken);
        await Touch(tile.TileDashboardID, cancellationToken);
        scope.Commit();
    }

    /// <summary>Writes a new tile row.</summary>
    /// <param name="tile">The tile, with the ID of its dashboard.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new tile's ID.</returns>
    private async Task<int> Insert(StoredTile tile, CancellationToken cancellationToken)
    {
        var info = new TileInfo
        {
            TileDashboardID = tile.DashboardId,
            TileKind = (int)tile.Kind,
            TileComponentIdentifier = tile.ComponentIdentifier,
            TileTitle = tile.Title,
            TileDescription = tile.Description,
            TileX = tile.Placement.X,
            TileY = tile.Placement.Y,
            TileWidth = tile.Placement.Width,
            TileHeight = tile.Placement.Height,
            TileView = tile.View,
            TileProperties = tile.Properties,
        };
        await tiles.SetAsync(info, cancellationToken);
        return info.TileID;
    }

    /// <summary>Moves a dashboard's last-modified time to now.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    private async Task Touch(int dashboardId, CancellationToken cancellationToken)
    {
        if (await dashboards.GetAsync(dashboardId, cancellationToken) is { } dashboard)
        {
            // Kentico skips saving an object with no changed column; the time stamp itself is the change.
            dashboard.DashboardLastModified = DateTime.Now;
            await dashboards.SetAsync(dashboard, cancellationToken);
        }
    }

    /// <summary>Maps a tile row to what the library reads.</summary>
    /// <param name="tile">The row.</param>
    /// <returns>The stored tile.</returns>
    private static StoredTile ToStored(TileInfo tile) =>
        new(tile.TileDashboardID, (ReportComponentKind)tile.TileKind, tile.TileComponentIdentifier, tile.TileView, tile.TileProperties)
        {
            Title = tile.TileTitle,
            Description = tile.TileDescription,
            Placement = new TilePlacement(tile.TileID, tile.TileX, tile.TileY, tile.TileWidth, tile.TileHeight),
            LastModified = tile.TileLastModified,
        };
}
