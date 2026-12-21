using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Decides which tiles a person may see: those of their views, when they are in any. They also need the permission of the tile's data source or widget, and View in every workspace the tile
/// reads from. On a dashboard that only the people of its views can open, being in a view is the consent to see its tiles: it stands in for
/// the Marketing data permission and the workspaces, never for a permission a developer declared. Whoever may not see a tile isn't told that it exists.
/// </summary>
/// <param name="tiles">Reads the dashboard's tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
/// <param name="options">The time the workspaces of a dashboard may take.</param>
internal sealed class TileVisibility(ITileStore tiles, ReportRegistry registry, IServiceProvider services, IOptions<ReportingOptions> options)
{
    /// <summary>
    /// Reads the tiles a person may be shown on a dashboard: those of one of their views, in its arrangement, or every tile when they are in no
    /// view, but none on a dashboard for the people of its views only. Someone who may edit the dashboard gets every tile, and may choose any view.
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
        var (views, seesWhole) = await ViewsOf(dashboardId, userId, hasPermission, cancellationToken);
        var view = views.FirstOrDefault(view => view.Id == viewId) ?? (seesWhole ? null : views.FirstOrDefault());
        return view is null && !seesWhole ? ([], views, 0) : (StoredView.Arrange(await tiles.List(dashboardId, cancellationToken), view), views, view?.Id ?? 0);
    }

    /// <summary>Tells for each of the given tiles whether a person has the access it needs, on their own or by being in a view. A tile outside their views isn't left out here. One that can't be checked counts as visible: it shows an error and no data.</summary>
    /// <param name="given">The tiles, all of one dashboard, which the person can open.</param>
    /// <param name="userId">The person; decides which views are theirs.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tiles in the given order.</returns>
    public async Task<IReadOnlyList<(StoredTile Tile, bool IsVisible)>> List(IReadOnlyList<StoredTile> given, int userId, Func<string, Task<bool>> hasPermission,
        Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken)
    {
        if (given.Count == 0)
        {
            return [];
        }

        var isConsented = await ConsentFor(given[0].DashboardId, userId, cancellationToken);

        // One limit for all tiles, so slow ones don't add up while the page opens.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var checkedTiles = new List<(StoredTile Tile, bool IsVisible)>();
        foreach (var tile in given)
        {
            checkedTiles.Add((tile, (await CheckAccess(tile, isConsented(tile), hasPermission, canView, timeout.Token, cancellationToken)).IsVisible));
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
    /// <returns>
    /// Whether the tile is visible; whether being in a view is what opens it, so the person may lack the access its data needs; and what went
    /// wrong when its workspaces couldn't be checked, then it may give no data.
    /// </returns>
    public async Task<(bool IsVisible, bool IsConsented, Exception? Failure)> Check(StoredTile tile, int userId, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken timeout, CancellationToken cancellationToken)
    {
        var (views, seesWhole) = await ViewsOf(tile.DashboardId, userId, hasPermission, cancellationToken);
        if (!seesWhole && !views.Any(view => view.Shows(tile.Placement.TileId)))
        {
            return (false, false, null);
        }

        var isConsented = (await ConsentFor(tile.DashboardId, userId, cancellationToken))(tile);
        var (isVisible, failure) = await CheckAccess(tile, isConsented, hasPermission, canView, timeout, cancellationToken);
        return (isVisible, isConsented, failure);
    }

    /// <summary>Finds the tiles a person can't share with others, because they don't have the access themselves or it can't be checked. That they are in a view themselves doesn't count.</summary>
    /// <param name="given">The tiles.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>Those of the given tiles.</returns>
    public async Task<IReadOnlyList<StoredTile>> FindNotShareable(IReadOnlyList<StoredTile> given, Func<string, Task<bool>> hasPermission,
        Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var refused = new List<StoredTile>();
        foreach (var tile in given)
        {
            if (await CheckAccess(tile, isConsented: false, hasPermission, canView, timeout.Token, cancellationToken) is not (true, null))
            {
                refused.Add(tile);
            }
        }

        return refused;
    }

    /// <summary>Tells whether being in a view stands in for a permission. A permission a developer declared always has to be granted.</summary>
    /// <param name="permission">The permission of a data source or widget.</param>
    /// <returns>True for Marketing data.</returns>
    public static bool IsConsentEnough(string permission) => permission == ReportingPermissions.MarketingData;

    /// <summary>Finds which tiles a person may see because they were put in a view.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>Tells it for a tile; always false on a dashboard that others can open too.</returns>
    private async Task<Func<StoredTile, bool>> ConsentFor(int dashboardId, int userId, CancellationToken cancellationToken)
    {
        if (await tiles.FindDashboard(dashboardId, cancellationToken) is not { ViewsOnly: true })
        {
            return _ => false;
        }

        var roles = await tiles.ListRoles(userId, cancellationToken);
        var theirs = (await tiles.ListViews(dashboardId, cancellationToken)).Where(view => view.IsFor(userId, roles)).ToList();
        var saved = (await tiles.List(dashboardId, cancellationToken))
            .Where(tile => theirs.Exists(view => view.Shows(tile.Placement.TileId)))
            .ToDictionary(tile => tile.Placement.TileId);

        // Compared with the saved tile, because an editor's unsaved change could point a tile of their view at data nobody shared with them.
        return tile => saved.TryGetValue(tile.Placement.TileId, out var shared) && shared.HasSameData(tile);
    }

    /// <summary>Reads the views a person can choose.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The person.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>
    /// The views in their order, all of them for someone who may edit the dashboard; and whether the person gets the whole dashboard: editors
    /// do, and people in no view, unless the dashboard is only for the people of its views.
    /// </returns>
    private async Task<(IReadOnlyList<StoredView> Views, bool SeesWhole)> ViewsOf(int dashboardId, int userId, Func<string, Task<bool>> hasPermission,
        CancellationToken cancellationToken)
    {
        var views = await tiles.ListViews(dashboardId, cancellationToken);
        if (await hasPermission(SystemPermissions.UPDATE))
        {
            return (views, true);
        }

        var roles = views.Count == 0 ? [] : await tiles.ListRoles(userId, cancellationToken);
        IReadOnlyList<StoredView> theirs = [.. views.Where(view => view.IsFor(userId, roles))];
        return (theirs, theirs.Count == 0 && await tiles.FindDashboard(dashboardId, cancellationToken) is not { ViewsOnly: true });
    }

    /// <summary>Tells whether a person has the access a tile needs, whatever view it is in.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="isConsented">Whether the person may see it because they were put in a view.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <returns>Whether the tile is visible, and what went wrong when its workspaces couldn't be checked; then it may give no data.</returns>
    private async Task<(bool IsVisible, Exception? Failure)> CheckAccess(StoredTile tile, bool isConsented, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
        CancellationToken timeout, CancellationToken cancellationToken)
    {
        if (registry.FindComponent(tile.ComponentIdentifier) is not { } component || component.Kind != tile.Kind)
        {
            return (true, null);
        }

        if (!(isConsented && IsConsentEnough(component.Permission)) && !await hasPermission(component.Permission))
        {
            return (false, null);
        }

        if (isConsented)
        {
            return (true, null);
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
