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
}
