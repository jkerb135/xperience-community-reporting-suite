using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Decides which tiles a person may see. Being able to see a dashboard or view is the consent to see its saved tiles: neither the Marketing
/// data permission nor access to the workspaces they read is needed, only a permission a developer declared. Adding a tile or changing its
/// data takes all of them, so nobody publishes data they may not see. Whoever may not see a tile isn't told that it exists.
/// </summary>
/// <param name="tiles">Reads the dashboard, its tiles and its views.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
/// <param name="options">The time the workspaces of a dashboard may take.</param>
internal sealed class TileVisibility(ITileStore tiles, ReportRegistry registry, IServiceProvider services, IOptions<ReportingOptions> options)
{
    /// <summary>Reads the tiles of the whole dashboard or of one view, as a person may be shown them.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="viewId">The view the person chose, 0 for the whole dashboard; null, or one they can't see, gives what they start on.</param>
    /// <returns>The tiles in reading order, whose developer permissions are still to be checked; what the person can choose; the ID of the view given, 0 for the whole dashboard.</returns>
    public async Task<(IReadOnlyList<StoredTile> Tiles, DashboardSheets Sheets, int ViewId)> Arrange(int dashboardId, ReportViewer viewer,
        CancellationToken cancellationToken, int? viewId = null)
    {
        var sheets = await SheetsOf(dashboardId, viewer, cancellationToken);
        if (!sheets.CanOpen)
        {
            return ([], sheets, 0);
        }

        int chosen = viewId is { } wanted && (wanted == 0 ? sheets.Whole : sheets.Views.Any(view => view.Id == wanted)) ? wanted : sheets.StartId;
        return (StoredView.Arrange(await tiles.List(dashboardId, cancellationToken), sheets.Views.FirstOrDefault(view => view.Id == chosen)), sheets, chosen);
    }

    /// <summary>Tells for each of the given tiles whether a person may see its data. One that can't be checked counts as visible: it shows an error and no data.</summary>
    /// <param name="given">The tiles, all of one dashboard, some perhaps with the person's unsaved changes.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tiles in the given order.</returns>
    public async Task<IReadOnlyList<(StoredTile Tile, bool IsVisible)>> List(IReadOnlyList<StoredTile> given, ReportViewer viewer,
        CancellationToken cancellationToken)
    {
        if (given.Count == 0)
        {
            return [];
        }

        var sheets = await SheetsOf(given[0].DashboardId, viewer, cancellationToken);
        var isShared = await SharedWith(given[0].DashboardId, sheets, cancellationToken);

        // One limit for all tiles, so slow ones don't add up while the page opens.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var checkedTiles = new List<(StoredTile Tile, bool IsVisible)>();
        foreach (var tile in given)
        {
            checkedTiles.Add((tile, isShared(tile)
                ? await HasDeveloperPermission(tile, viewer.HasPermission)
                : sheets.Whole && (await CheckOwnAccess(tile, viewer, timeout.Token, cancellationToken)).IsAllowed));
        }

        return checkedTiles;
    }

    /// <summary>Tells whether a person may see a tile. The tile of a data source or widget that is no longer registered has nothing to check and is visible to whoever sees the dashboard or view it is on.</summary>
    /// <param name="tile">The tile, perhaps with the person's unsaved changes.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <param name="viewId">The saved view the person opened, 0 for the whole dashboard; null to find where they see the tile.</param>
    /// <returns>
    /// Whether the tile is visible there; whether the person has the access to its data on their own, without the dashboard; what went wrong
    /// when a tile that isn't saved like this couldn't be checked, then it may give no data; and the view, null for the whole dashboard.
    /// </returns>
    public async Task<(bool IsVisible, bool HasOwnAccess, Exception? Failure, StoredView? View)> Check(StoredTile tile, ReportViewer viewer,
        CancellationToken timeout, CancellationToken cancellationToken, int? viewId = null)
    {
        var sheets = await SheetsOf(tile.DashboardId, viewer, cancellationToken);
        var (found, view) = sheets.Locate(tile.Placement.TileId, viewId);
        if (!found)
        {
            return (false, false, null, null);
        }

        bool isShared = (await SharedWith(tile.DashboardId, sheets, cancellationToken))(tile);
        if (isShared && !await HasDeveloperPermission(tile, viewer.HasPermission))
        {
            return (false, false, null, null);
        }

        var (isAllowed, failure) = await CheckOwnAccess(tile, viewer, timeout, cancellationToken);
        return isShared ? (true, isAllowed && failure is null, null, view) : (isAllowed, isAllowed && failure is null, failure, view);
    }

    /// <summary>Finds the tiles a person can't publish, because they don't have the access to the data on their own or it can't be checked. That a dashboard shows them the tile doesn't count.</summary>
    /// <param name="given">The tiles.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>Those of the given tiles.</returns>
    public async Task<IReadOnlyList<StoredTile>> FindNotPublishable(IReadOnlyList<StoredTile> given, ReportViewer viewer,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var refused = new List<StoredTile>();
        foreach (var tile in given)
        {
            if (await CheckOwnAccess(tile, viewer, timeout.Token, cancellationToken) is not (true, null))
            {
                refused.Add(tile);
            }
        }

        return refused;
    }

    /// <summary>Tells whether a permission was declared by a developer and so always has to be granted, also to see a saved tile.</summary>
    /// <param name="permission">The permission of a data source or widget.</param>
    /// <returns>False for Marketing data.</returns>
    public static bool IsDeveloperPermission(string permission) => permission != ReportingPermissions.MarketingData;

    /// <summary>Finds what a person can see of a dashboard.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>What they can see; nothing when the dashboard is gone.</returns>
    private async Task<DashboardSheets> SheetsOf(int dashboardId, ReportViewer viewer, CancellationToken cancellationToken) =>
        await tiles.FindDashboard(dashboardId, cancellationToken) is { } dashboard
            ? await DashboardSheets.Find(tiles, dashboard, viewer, cancellationToken)
            : DashboardSheets.None;

    /// <summary>Finds which tiles a person may see because the dashboard or a view shows them.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="sheets">What the person can see of it.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Tells it for a tile.</returns>
    private async Task<Func<StoredTile, bool>> SharedWith(int dashboardId, DashboardSheets sheets, CancellationToken cancellationToken)
    {
        var saved = (await tiles.List(dashboardId, cancellationToken))
            .Where(tile => sheets.Shows(tile.Placement.TileId))
            .ToDictionary(tile => tile.Placement.TileId);

        // Compared with the saved tile, because an editor's unsaved change could point it at data nobody published.
        return tile => saved.TryGetValue(tile.Placement.TileId, out var shared) && shared.HasSameData(tile);
    }

    /// <summary>Tells whether a person has the permission a tile's developer declared, if any.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <returns>True when they have it or none is needed.</returns>
    private async Task<bool> HasDeveloperPermission(StoredTile tile, Func<string, Task<bool>> hasPermission) =>
        registry.FindFor(tile) is not { } component || !IsDeveloperPermission(component.Permission) || await hasPermission(component.Permission);

    /// <summary>Tells whether a person has the access to a tile's data on their own: the permission of its data source or widget, and View in every workspace it reads.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <returns>Whether they have it, and what went wrong when its workspaces couldn't be checked; then the tile may give no data.</returns>
    private async Task<(bool IsAllowed, Exception? Failure)> CheckOwnAccess(StoredTile tile, ReportViewer viewer,
        CancellationToken timeout, CancellationToken cancellationToken)
    {
        if (registry.FindFor(tile) is not { } component)
        {
            return (true, null);
        }

        if (!await viewer.HasPermission(component.Permission))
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
                if (!await viewer.CanView(workspace))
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
