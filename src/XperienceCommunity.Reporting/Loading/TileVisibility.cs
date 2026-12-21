using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Decides which tiles a person may see: they need the permission of the tile's data source or widget, and View in every workspace the tile
/// reads from. Whoever may not see a tile isn't told that it exists.
/// </summary>
/// <param name="tiles">Reads the dashboard's tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
/// <param name="options">The time the workspaces of a dashboard may take.</param>
internal sealed class TileVisibility(ITileStore tiles, ReportRegistry registry, IServiceProvider services, IOptions<ReportingOptions> options)
{
    /// <summary>Tells for each tile of a dashboard whether a person may see it. A tile that can't be checked counts as visible: it shows an error and no data.</summary>
    /// <param name="dashboardId">The dashboard, which the person can open.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tiles in reading order.</returns>
    public async Task<IReadOnlyList<(StoredTile Tile, bool IsVisible)>> List(int dashboardId, Func<string, Task<bool>> hasPermission,
        Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken) =>
        await List(await tiles.List(dashboardId, cancellationToken), hasPermission, canView, cancellationToken);

    /// <summary>Tells for each of the given tiles whether a person may see it. A tile that can't be checked counts as visible: it shows an error and no data.</summary>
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
            checkedTiles.Add((tile, (await Check(tile, hasPermission, canView, timeout.Token, cancellationToken)).IsVisible));
        }

        return checkedTiles;
    }

    /// <summary>Tells whether a person may see a tile. The tile of a data source or widget that is no longer registered has nothing to check and is visible.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view the data of a workspace.</param>
    /// <param name="timeout">Ends reading the workspaces.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then the check throws because of time.</param>
    /// <returns>Whether the tile is visible, and what went wrong when its workspaces couldn't be checked; then it may give no data.</returns>
    public async Task<(bool IsVisible, Exception? Failure)> Check(StoredTile tile, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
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
