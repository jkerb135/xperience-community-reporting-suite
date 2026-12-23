using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Asks a tile's data source or widget which workspaces it reads from.</summary>
internal static class TileWorkspaces
{
    /// <summary>Gives the workspaces for a tile's settings.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The workspaces.</returns>
    public static Task<IReadOnlyList<ReportWorkspace>> Get(object component, object? settings, CancellationToken cancellationToken) =>
        component is ReportWidget widget
            ? widget.GetWorkspacesWithSettings(settings, cancellationToken)
            : ((ReportDataSource)component).GetWorkspacesWithSettings(settings, cancellationToken);

    /// <summary>Gives the workspaces of a stored tile.</summary>
    /// <param name="tile">The tile. Settings that can't be read count as the defaults here; the load refuses them.</param>
    /// <param name="component">Its data source or widget.</param>
    /// <param name="services">Creates the data source or widget.</param>
    /// <param name="cancellationToken">Ends the lookup, also of a component that ignores it.</param>
    /// <returns>The workspaces.</returns>
    public static Task<IReadOnlyList<ReportWorkspace>> Of(StoredTile tile, ReportComponentRegistration component, IServiceProvider services, CancellationToken cancellationToken)
    {
        object? settings = null;
        if (component.SettingsType is { } settingsType)
        {
            TileSettingsJson.TryRead(tile.Properties, settingsType, out settings);
        }

        return Get(services.GetRequiredService(component.ComponentType), settings, cancellationToken).WaitAsync(cancellationToken);
    }
}
