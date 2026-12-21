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
