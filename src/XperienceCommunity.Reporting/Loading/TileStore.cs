using CMS.DataEngine;
using CMS.Workspaces;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes stored tiles, and reads, creates and replaces dashboards, through Kentico's info providers.</summary>
/// <param name="tiles">The tile provider.</param>
/// <param name="dashboards">The dashboard provider; saving a dashboard updates its last-modified time.</param>
/// <param name="workspaces">The workspace provider.</param>
internal sealed class TileStore(IInfoProvider<TileInfo> tiles, IInfoProvider<DashboardInfo> dashboards, IInfoProvider<WorkspaceInfo> workspaces) : ITileStore
{
    /// <inheritdoc />
    public async Task<StoredDashboard?> FindDashboard(string codeName, CancellationToken cancellationToken) =>
        (await dashboards.Get()
            .WhereEquals(nameof(DashboardInfo.DashboardName), codeName)
            .TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(ToStored)
            .FirstOrDefault();

    /// <inheritdoc />
    public async Task<StoredDashboard?> FindDashboard(int dashboardId, CancellationToken cancellationToken) =>
        await dashboards.GetAsync(dashboardId, cancellationToken) is { } dashboard ? ToStored(dashboard) : null;

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken) =>
        [.. (await workspaces.Get()
            .OrderBy(nameof(WorkspaceInfo.WorkspaceDisplayName))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(workspace => new StoredWorkspace(workspace.WorkspaceID, workspace.WorkspaceName, workspace.WorkspaceDisplayName))];

    /// <inheritdoc />
    public async Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> ListDashboards(CancellationToken cancellationToken)
    {
        var counts = (await tiles.Get()
            .Columns(nameof(TileInfo.TileID), nameof(TileInfo.TileDashboardID))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .CountBy(tile => tile.TileDashboardID)
            .ToDictionary();
        return [.. (await dashboards.Get()
            .OrderBy(nameof(DashboardInfo.DashboardDisplayName))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(dashboard => (ToStored(dashboard), counts.GetValueOrDefault(dashboard.DashboardID)))];
    }

    /// <inheritdoc />
    public async Task<int> AddDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        var info = new DashboardInfo
        {
            DashboardName = dashboard.CodeName,
            DashboardDisplayName = dashboard.DisplayName,
            DashboardDefaultRangeDays = dashboard.DefaultRangeDays,
            DashboardWorkspaceID = dashboard.WorkspaceId ?? 0,
        };
        using var scope = new CMSTransactionScope();
        await dashboards.SetAsync(info, cancellationToken);
        foreach (var tile in newTiles)
        {
            await Insert(tile with { DashboardId = info.DashboardID }, cancellationToken);
        }

        scope.Commit();
        return info.DashboardID;
    }

    /// <inheritdoc />
    public async Task ReplaceDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        using var scope = new CMSTransactionScope();
        var info = await dashboards.GetAsync(dashboard.Id, cancellationToken)
            ?? throw new InvalidOperationException("The dashboard to replace no longer exists.");
        foreach (var tile in await tiles.Get().WhereEquals(nameof(TileInfo.TileDashboardID), dashboard.Id).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
        {
            await tiles.DeleteAsync(tile, cancellationToken);
        }

        foreach (var tile in newTiles)
        {
            await Insert(tile with { DashboardId = dashboard.Id }, cancellationToken);
        }

        info.DashboardDisplayName = dashboard.DisplayName;
        info.DashboardDefaultRangeDays = dashboard.DefaultRangeDays;
        info.DashboardWorkspaceID = dashboard.WorkspaceId ?? 0;

        // Kentico skips saving an object with no changed column; the time stamp marks a change of the tiles alone.
        info.DashboardLastModified = DateTime.Now;
        await dashboards.SetAsync(info, cancellationToken);
        scope.Commit();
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
    public async Task ReplaceTiles(int dashboardId, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        var wanted = newTiles.ToDictionary(tile => tile.Placement.TileId);
        using var scope = new CMSTransactionScope();
        foreach (var row in await tiles.Get().WhereEquals(nameof(TileInfo.TileDashboardID), dashboardId).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
        {
            if (!wanted.Remove(row.TileID, out var tile))
            {
                await tiles.DeleteAsync(row, cancellationToken);
                continue;
            }

            Fill(row, tile);
            if (row.HasChanged)
            {
                await tiles.SetAsync(row, cancellationToken);
            }
        }

        foreach (var tile in wanted.Values)
        {
            await Insert(tile with { DashboardId = dashboardId }, cancellationToken);
        }

        if (await dashboards.GetAsync(dashboardId, cancellationToken) is { } dashboard)
        {
            // Kentico skips saving an object with no changed column; the time stamp itself is the change.
            dashboard.DashboardLastModified = DateTime.Now;
            await dashboards.SetAsync(dashboard, cancellationToken);
        }

        scope.Commit();
    }

    /// <summary>Writes a new tile row.</summary>
    /// <param name="tile">The tile, with the ID of its dashboard.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    private async Task Insert(StoredTile tile, CancellationToken cancellationToken)
    {
        var row = new TileInfo { TileDashboardID = tile.DashboardId };
        Fill(row, tile);
        await tiles.SetAsync(row, cancellationToken);
    }

    /// <summary>Copies everything but the IDs and the last-modified time from a tile to its row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="tile">The tile.</param>
    private static void Fill(TileInfo row, StoredTile tile)
    {
        row.TileKind = (int)tile.Kind;
        row.TileComponentIdentifier = tile.ComponentIdentifier;
        row.TileTitle = tile.Title;
        row.TileDescription = tile.Description;
        row.TileX = tile.Placement.X;
        row.TileY = tile.Placement.Y;
        row.TileWidth = tile.Placement.Width;
        row.TileHeight = tile.Placement.Height;
        row.TileView = tile.View;
        row.TileProperties = tile.Properties;
    }

    /// <summary>Maps a dashboard row to what the library reads.</summary>
    /// <param name="dashboard">The row.</param>
    /// <returns>The stored dashboard.</returns>
    private static StoredDashboard ToStored(DashboardInfo dashboard) =>
        new(dashboard.DashboardID, dashboard.DashboardName, dashboard.DashboardDisplayName, dashboard.DashboardDefaultRangeDays,
            dashboard.DashboardWorkspaceID is > 0 and var workspaceId ? workspaceId : null);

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
