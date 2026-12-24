using System.Text.Json;

using CMS.DataEngine;
using CMS.Membership;
using CMS.Workspaces;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Reads and writes stored tiles, and reads, creates and replaces dashboards, through Kentico's info providers. Reads the tiles and the views of
/// a dashboard once per request, because every permission check of the request asks for them; writing makes it read them again.
/// </summary>
/// <param name="tiles">The tile provider.</param>
/// <param name="dashboards">The dashboard provider; saving a dashboard updates its last-modified time.</param>
/// <param name="workspaces">The workspace provider.</param>
/// <param name="views">The view provider.</param>
/// <param name="userRoles">Reads who has which role.</param>
/// <param name="users">Reads who is an administrator.</param>
internal sealed class TileStore(IInfoProvider<TileInfo> tiles, IInfoProvider<DashboardInfo> dashboards, IInfoProvider<WorkspaceInfo> workspaces,
    IInfoProvider<ViewInfo> views, IInfoProvider<UserRoleInfo> userRoles, IInfoProvider<UserInfo> users) : ITileStore
{
    private readonly Dictionary<int, IReadOnlyList<StoredTile>> knownTiles = [];
    private readonly Dictionary<int, IReadOnlyList<StoredView>> knownViews = [];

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
        var ids = (await tiles.Get()
            .Columns(nameof(TileInfo.TileID), nameof(TileInfo.TileGUID), nameof(TileInfo.TileDashboardID))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToLookup(tile => tile.TileDashboardID);
        var rows = (await views.Get()
            .OrderBy(nameof(ViewInfo.ViewOrder), nameof(ViewInfo.ViewID))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToLookup(row => row.ViewDashboardID);
        var listed = new List<(StoredDashboard Dashboard, int TileCount)>();
        foreach (var dashboard in await dashboards.Get()
            .OrderBy(nameof(DashboardInfo.DashboardDisplayName))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
        {
            // Whoever lists dashboards goes on to ask for the views of each, to find out who can open it.
            int id = dashboard.DashboardID;
            knownViews[id] = ToStored(rows[id], ids[id]);
            listed.Add((ToStored(dashboard), ids[id].Count()));
        }

        return listed;
    }

    /// <inheritdoc />
    public async Task<int> AddDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken)
    {
        var info = new DashboardInfo
        {
            DashboardName = dashboard.CodeName,
            DashboardDisplayName = dashboard.DisplayName,
            DashboardDefaultRangeDays = dashboard.DefaultRangeDays,
            DashboardWorkspaceID = dashboard.WorkspaceId ?? 0,
        };
        Fill(info, dashboard.FilterList);
        info.SetAudience(dashboard.Audience);
        if (info.DashboardName.Length == 0)
        {
            // The code name names the dashboard's continuous integration file; Kentico makes it unique.
            info.Generalized.EnsureCodeName();
        }

        Forget();
        using var scope = new CMSTransactionScope();
        await dashboards.SetAsync(info, cancellationToken);
        var guids = new Dictionary<int, Guid>();
        foreach (var tile in newTiles)
        {
            guids[tile.Placement.TileId] = await Insert(tile with { DashboardId = info.DashboardID }, cancellationToken);
        }

        foreach (var (order, view) in newViews.Index())
        {
            var row = Fill(new ViewInfo { ViewDashboardID = info.DashboardID }, view.Audience);
            Fill(row, order, view, guids);
            await views.SetAsync(row, cancellationToken);
        }

        scope.Commit();
        return info.DashboardID;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<(int DashboardId, IReadOnlyList<string> Hidden, IReadOnlyList<string> Added)>> ListWithoutFilterList(CancellationToken cancellationToken) =>
        [.. (await dashboards.Get()
            .WhereEmpty(nameof(DashboardInfo.DashboardFilters))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))

            // Columns of earlier versions; a database that never had them gives nothing.
            .Select(dashboard => (dashboard.DashboardID, Read<string>(dashboard.GetStringValue("DashboardHiddenFilters", string.Empty)),
                Read<string>(dashboard.GetStringValue("DashboardAddedFilters", string.Empty))))];

    /// <inheritdoc />
    public async Task WriteFilterList(int dashboardId, IReadOnlyList<string> filters, CancellationToken cancellationToken)
    {
        // Read again: another server of a web farm may have been first, and somebody may have changed the filters since.
        if (await dashboards.Get().WhereEquals(nameof(DashboardInfo.DashboardID), dashboardId).WhereEmpty(nameof(DashboardInfo.DashboardFilters)).TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken) is { } rows && rows.FirstOrDefault() is { } dashboard)
        {
            dashboard.DashboardFilters = JsonSerializer.Serialize(filters);
            dashboard.DashboardFilterByAnyItem = false;
            await dashboards.SetAsync(dashboard, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task ReplaceDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        Forget();
        using var scope = new CMSTransactionScope();
        var info = await dashboards.GetAsync(dashboard.Id, cancellationToken)
            ?? throw new InvalidOperationException("The dashboard to replace no longer exists.");

        // Tiles come without IDs here. The same data and title count as the same tile, which keeps it in the views that show it.
        var left = (await List(dashboard.Id, cancellationToken)).ToList();
        await Write(dashboard.Id, [.. newTiles.Select((tile, index) =>
        {
            var same = left.Find(old => old.ComponentIdentifier == tile.ComponentIdentifier && old.Title == tile.Title);
            left.Remove(same!);
            return tile with { Placement = tile.Placement with { TileId = same?.Placement.TileId ?? (-1 - index) } };
        })], cancellationToken);

        info.DashboardDisplayName = dashboard.DisplayName;
        info.DashboardDefaultRangeDays = dashboard.DefaultRangeDays;
        info.DashboardWorkspaceID = dashboard.WorkspaceId ?? 0;
        Fill(info, dashboard.FilterList);

        // Kentico skips saving an object with no changed column; the time stamp marks a change of the tiles alone.
        info.DashboardLastModified = DateTime.Now;
        await dashboards.SetAsync(info, cancellationToken);
        scope.Commit();
        Forget();
    }

    /// <inheritdoc />
    public async Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken) =>
        await tiles.GetAsync(tileId, cancellationToken) is { } tile ? ToStored(tile) : null;

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredTile>> List(int dashboardId, CancellationToken cancellationToken) =>
        knownTiles.GetOrRead<int, IReadOnlyList<StoredTile>>(dashboardId, async () =>
            [.. (await tiles.Get()
                .WhereEquals(nameof(TileInfo.TileDashboardID), dashboardId)
                .OrderBy(nameof(TileInfo.TileY), nameof(TileInfo.TileX))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
                .Select(ToStored)]);

    /// <inheritdoc />
    public async Task ReplaceTiles(int dashboardId, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken, FilterList? filters = null)
    {
        Forget();
        using var scope = new CMSTransactionScope();
        var guids = await Write(dashboardId, newTiles, cancellationToken);
        var old = (await ViewRows(dashboardId, cancellationToken)).ToDictionary(row => row.ViewID);
        foreach (var (order, view) in newViews.Index())
        {
            // The audience of a saved view may have changed in the dashboard's settings since the view was read, so only a new view gets one here.
            var row = old.Remove(view.Id, out var existing) ? existing : Fill(new ViewInfo { ViewDashboardID = dashboardId }, view.Audience);
            Fill(row, order, view, guids);
            if (row.HasChanged)
            {
                await views.SetAsync(row, cancellationToken);
            }
        }

        foreach (var row in old.Values)
        {
            await views.DeleteAsync(row, cancellationToken);
        }

        if (await dashboards.GetAsync(dashboardId, cancellationToken) is { } dashboard)
        {
            // Kentico skips saving an object with no changed column; the time stamp marks a change of the tiles or views alone.
            dashboard.DashboardLastModified = DateTime.Now;
            if (filters is not null)
            {
                Fill(dashboard, filters);
            }

            await dashboards.SetAsync(dashboard, cancellationToken);
        }

        scope.Commit();
        Forget();
    }

    /// <inheritdoc />
    public async Task SaveViewAudiences(int dashboardId, IReadOnlyDictionary<int, SheetAudience> audiences, CancellationToken cancellationToken)
    {
        Forget();
        using var scope = new CMSTransactionScope();
        foreach (var row in await ViewRows(dashboardId, cancellationToken))
        {
            if (audiences.TryGetValue(row.ViewID, out var audience) && Fill(row, audience).HasChanged)
            {
                await views.SetAsync(row, cancellationToken);
            }
        }

        scope.Commit();
        Forget();
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredView>> ListViews(int dashboardId, CancellationToken cancellationToken) =>
        knownViews.GetOrRead(dashboardId, async () =>
            await ViewRows(dashboardId, cancellationToken) is { Count: > 0 } rows
                ? ToStored(rows, await tiles.Get()
                    .Columns(nameof(TileInfo.TileID), nameof(TileInfo.TileGUID))
                    .WhereEquals(nameof(TileInfo.TileDashboardID), dashboardId)
                    .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
                : []);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<int>> ListRoles(int userId, CancellationToken cancellationToken) =>
        [.. (await userRoles.Get()
            .WhereEquals(nameof(UserRoleInfo.UserID), userId)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(row => row.RoleID)];

    /// <inheritdoc />
    public async Task<bool> IsAdministrator(int userId, CancellationToken cancellationToken) =>
        (await users.GetAsync(userId, cancellationToken))?.IsAdministrator() == true;

    /// <summary>Makes the next read of tiles and views go to the database.</summary>
    private void Forget()
    {
        knownTiles.Clear();
        knownViews.Clear();
    }

    /// <summary>Reads the rows of a dashboard's views.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The rows in the order of the views.</returns>
    private async Task<IReadOnlyList<ViewInfo>> ViewRows(int dashboardId, CancellationToken cancellationToken) =>
        [.. await views.Get()
            .WhereEquals(nameof(ViewInfo.ViewDashboardID), dashboardId)
            .OrderBy(nameof(ViewInfo.ViewOrder), nameof(ViewInfo.ViewID))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)];

    /// <summary>Reads a list from a view's column.</summary>
    /// <typeparam name="T">What it holds.</typeparam>
    /// <param name="json">The JSON this class wrote; empty for none.</param>
    /// <returns>The items.</returns>
    private static IReadOnlyList<T> Read<T>(string json) => json.Length == 0 ? [] : JsonSerializer.Deserialize<List<T>>(json) ?? [];

    /// <summary>Replaces a dashboard's tile rows: a tile whose ID the dashboard has keeps its row, and is written only when it changed.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="newTiles">Every tile; the IDs are unique.</param>
    /// <param name="cancellationToken">Cancels the writes.</param>
    /// <returns>The GUID of each tile by the ID it was given with.</returns>
    private async Task<IReadOnlyDictionary<int, Guid>> Write(int dashboardId, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        var wanted = newTiles.ToDictionary(tile => tile.Placement.TileId);
        var guids = new Dictionary<int, Guid>();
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

            guids[row.TileID] = row.TileGUID;
        }

        foreach (var (id, tile) in wanted)
        {
            guids[id] = await Insert(tile with { DashboardId = dashboardId }, cancellationToken);
        }

        return guids;
    }

    /// <summary>Writes a new tile row.</summary>
    /// <param name="tile">The tile, with the ID of its dashboard.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new tile's GUID.</returns>
    private async Task<Guid> Insert(StoredTile tile, CancellationToken cancellationToken)
    {
        var row = new TileInfo { TileDashboardID = tile.DashboardId };
        Fill(row, tile);
        await tiles.SetAsync(row, cancellationToken);
        return row.TileGUID;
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
        row.TileFilters = tile.Filters;
    }

    /// <summary>Copies a dashboard's filters to its row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="filters">The filters.</param>
    private static void Fill(DashboardInfo row, FilterList filters)
    {
        row.DashboardFilters = JsonSerializer.Serialize(filters.Identifiers);
        row.DashboardFilterByAnyItem = filters.ByAnyItem;
        row.DashboardFilterValues = filters.Values.Count == 0 ? string.Empty : JsonSerializer.Serialize(filters.Values);
    }

    /// <summary>Copies a view to its row, with its tiles by GUID; who can see it is left as the row has it.</summary>
    /// <param name="row">The row.</param>
    /// <param name="order">The view's place among the dashboard's views, from 0.</param>
    /// <param name="view">The view.</param>
    /// <param name="guids">The GUID of each tile by the ID the view has it under.</param>
    private static void Fill(ViewInfo row, int order, StoredView view, IReadOnlyDictionary<int, Guid> guids)
    {
        row.ViewName = view.Name;
        row.ViewOrder = order;
        row.ViewTiles = JsonSerializer.Serialize(view.Places.Select(place => new ViewPlace(guids[place.TileId], place.X, place.Y, place.Width, place.Height)));
        row.ViewFilters = view.Filters.Count == 0 ? string.Empty : JsonSerializer.Serialize(view.Filters);
    }

    /// <summary>Sets who can see a view on its row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="audience">Who can.</param>
    /// <returns>The same row.</returns>
    private static ViewInfo Fill(ViewInfo row, SheetAudience audience)
    {
        row.ViewIsRestricted = audience.IsRestricted;
        row.ViewRoles = JsonSerializer.Serialize(audience.Roles);
        row.ViewUsers = JsonSerializer.Serialize(audience.Users);
        return row;
    }

    /// <summary>Maps a dashboard row to what the library reads.</summary>
    /// <param name="dashboard">The row.</param>
    /// <returns>The stored dashboard.</returns>
    private static StoredDashboard ToStored(DashboardInfo dashboard) =>
        new(dashboard.DashboardID, dashboard.DashboardName, dashboard.DashboardDisplayName, dashboard.DashboardDefaultRangeDays,
            dashboard.DashboardWorkspaceID is > 0 and var workspaceId ? workspaceId : null)
        {
            Audience = new SheetAudience(dashboard.DashboardIsRestricted, Read<int>(dashboard.DashboardRoles), Read<int>(dashboard.DashboardUsers)),
            Filters = Read<string>(dashboard.DashboardFilters),
            FiltersByAnyItem = dashboard.DashboardFilterByAnyItem,
            FilterValues = dashboard.DashboardFilterValues.Length == 0 ? FilterList.NoValues
                : JsonSerializer.Deserialize<Dictionary<string, IReadOnlyList<string>>>(dashboard.DashboardFilterValues)!,
        };

    /// <summary>Maps the view rows of one dashboard to what the library reads.</summary>
    /// <param name="rows">The view rows, in the order of the views.</param>
    /// <param name="tileRows">The dashboard's tile rows, with ID and GUID.</param>
    /// <returns>The stored views, without places of tiles that are gone.</returns>
    private static IReadOnlyList<StoredView> ToStored(IEnumerable<ViewInfo> rows, IEnumerable<TileInfo> tileRows)
    {
        var ids = tileRows.ToDictionary(tile => tile.TileGUID, tile => tile.TileID);
        return [.. rows.Select(row => new StoredView(row.ViewID, row.ViewName,
            [.. Read<ViewPlace>(row.ViewTiles).Where(place => ids.ContainsKey(place.Tile)).Select(place => new TilePlacement(ids[place.Tile], place.X, place.Y, place.Width, place.Height))],
            Read<int>(row.ViewRoles), Read<int>(row.ViewUsers), row.ViewIsRestricted)
        {
            Filters = row.ViewFilters.Length == 0 ? [] : JsonSerializer.Deserialize<Dictionary<string, ViewFilterRule>>(row.ViewFilters)!,
        })];
    }

    /// <summary>Maps a tile row to what the library reads.</summary>
    /// <param name="tile">The row.</param>
    /// <returns>The stored tile.</returns>
    private static StoredTile ToStored(TileInfo tile) =>
        new(tile.TileDashboardID, (ReportComponentKind)tile.TileKind, tile.TileComponentIdentifier, tile.TileView, tile.TileProperties)
        {
            Title = tile.TileTitle,
            Description = tile.TileDescription,
            Filters = string.IsNullOrEmpty(tile.TileFilters) ? null : tile.TileFilters,
            Placement = new TilePlacement(tile.TileID, tile.TileX, tile.TileY, tile.TileWidth, tile.TileHeight),
            LastModified = tile.TileLastModified,
        };

    /// <summary>A tile of a view as its column stores it. The GUID stays the same on every environment; the ID doesn't.</summary>
    /// <param name="Tile">The tile's GUID.</param>
    /// <param name="X">The first column, from 0.</param>
    /// <param name="Y">The first row, from 0.</param>
    /// <param name="Width">The width in columns.</param>
    /// <param name="Height">The height in rows.</param>
    private sealed record ViewPlace(Guid Tile, int X, int Y, int Width, int Height);
}
