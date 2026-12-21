using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Decides which tiles a person may see: those of their views, when they are in any. They also need the permission of the tile's data source or widget, and View in every workspace the tile
/// reads from. Whoever may not see a tile isn't told that it exists.
/// </summary>
/// <param name="tiles">Reads the dashboard's tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
/// <param name="options">The time the workspaces of a dashboard may take.</param>
internal sealed class TileVisibility(ITileStore tiles, ReportRegistry registry, IServiceProvider services, IOptions<ReportingOptions> options)
{
    /// <summary>
    /// Reads the tiles a person may be shown on a dashboard: those of one of their views, in its arrangement, or every tile when they are in no
    /// view. Someone who may edit the dashboard gets every tile, and may choose any view.
    /// </summary>
    /// <param name="dashboardId">The dashboard, which the person can open.</param>
    /// <param name="userId">The person; decides which views are theirs.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="viewId">The view the person chose; 0, or one that isn't theirs, gives the one they start on.</param>
    /// <returns>The tiles in reading order, whose own permissions are still to be checked; the views the person can choose; the ID of the one given, 0 for every tile.</returns>
    public async Task<(IReadOnlyList<StoredTile> Tiles, IReadOnlyList<StoredView> Views, int ViewId)> Arrange(int dashboardId, int userId,
        Func<string, Task<bool>> hasPermission, CancellationToken cancellationToken, int viewId = 0)
    {
        var (views, isEditor) = await ViewsOf(dashboardId, userId, hasPermission, cancellationToken);
        var view = views.FirstOrDefault(view => view.Id == viewId) ?? (isEditor ? null : views.FirstOrDefault());
        return (StoredView.Arrange(await tiles.List(dashboardId, cancellationToken), view), views, view?.Id ?? 0);
    }

    /// <summary>Tells for each of the given tiles whether a person has the access it needs. Which views they are in doesn't matter here. A tile that can't be checked counts as visible: it shows an error and no data.</summary>
    /// <param name="given">The tiles, all of one dashboard, which the person can open.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tiles in the given order.</returns>
    public async Task<IReadOnlyList<(StoredTile Tile, bool IsVisible)>> List(IReadOnlyList<StoredTile> given, Func<string, Task<bool>> hasPermission,
        Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken)
    {
        // One limit for all tiles, so slow ones don't add up while the page opens.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var checkedTiles = new List<(StoredTile Tile, bool IsVisible)>();
        foreach (var tile in given)
        {
            checkedTiles.Add((tile, (await CheckAccess(tile, hasPermission, canView, timeout.Token, cancellationToken)).IsVisible));
        }

        return checkedTiles;
    }

    /// <summary>Tells whether a person may see a tile: it is in one of their views, if they have any, and they have the access it needs. The tile of a data source or widget that is no longer registered has nothing to check and is visible.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="userId">The person; decides which views are theirs.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <returns>Whether the tile is visible, and what went wrong when its workspaces couldn't be checked; then it may give no data.</returns>
    public async Task<(bool IsVisible, Exception? Failure)> Check(StoredTile tile, int userId, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken timeout, CancellationToken cancellationToken)
    {
        var (views, isEditor) = await ViewsOf(tile.DashboardId, userId, hasPermission, cancellationToken);
        return isEditor || views.Count == 0 || views.Any(view => view.Shows(tile.Placement.TileId))
            ? await CheckAccess(tile, hasPermission, canView, timeout, cancellationToken)
            : (false, null);
    }

    /// <summary>Reads the views a person can choose.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The person.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The views in their order, all of them for someone who may edit the dashboard; and whether they may.</returns>
    private async Task<(IReadOnlyList<StoredView> Views, bool IsEditor)> ViewsOf(int dashboardId, int userId, Func<string, Task<bool>> hasPermission,
        CancellationToken cancellationToken)
    {
        var views = await tiles.ListViews(dashboardId, cancellationToken);
        if (views.Count == 0)
        {
            return (views, false);
        }

        if (await hasPermission(SystemPermissions.UPDATE))
        {
            return (views, true);
        }

        var roles = await tiles.ListRoles(userId, cancellationToken);
        return ([.. views.Where(view => view.IsFor(userId, roles))], false);
    }

    /// <summary>Tells whether a person has the access a tile needs, whatever view it is in.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <returns>Whether the tile is visible, and what went wrong when its workspaces couldn't be checked; then it may give no data.</returns>
    private async Task<(bool IsVisible, Exception? Failure)> CheckAccess(StoredTile tile, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken timeout, CancellationToken cancellationToken)
    {
        if (registry.FindComponent(tile.ComponentIdentifier) is not { } component || component.Kind != tile.Kind)
        {
            return (true, null);
        }

        if (!await hasPermission(component.Permission))
        {
            return (false, null);
        }

        // Settings that can't be read count as the defaults here; the load refuses them.
        object? settings = null;
        if (component.SettingsType is { } settingsType)
        {
            TileSettingsJson.TryRead(tile.Properties, settingsType, out settings);
        }

        try
        {
            foreach (var workspace in await TileWorkspaces.Get(services.GetRequiredService(component.ComponentType), settings, timeout).WaitAsync(timeout))
            {
                if (!await canView(workspace))
                {
                    return (false, null);
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return (true, exception);
        }

        return (true, null);
    }
}
