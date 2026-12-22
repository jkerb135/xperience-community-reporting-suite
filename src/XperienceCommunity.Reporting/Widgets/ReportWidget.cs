namespace XperienceCommunity.Reporting;

/// <summary>
/// A report widget without settings: loads the data of one dashboard tile. Register it with
/// <see cref="RegisterReportWidgetAttribute{TWidget}"/>. Widgets are created through dependency injection, scoped to the request.
/// Derive from <see cref="ReportWidget{TProperties}"/> instead for a widget that admin users configure.
/// </summary>
public abstract class ReportWidget
{
    /// <summary>
    /// Names the workspaces the widget reads from. Called on every load, before the cache; a user who can't view all of them gets no data.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces; none by default, so only the registration's permission is checked.</returns>
    public virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([]);

    /// <summary>Loads the tile's data for the selected range and filters.</summary>
    /// <param name="context">The selected date range, its previous period, and the values of the filters the widget declared.</param>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>
    /// A <see cref="KpiResult"/>, <see cref="SeriesResult"/>, <see cref="BreakdownResult"/> or <see cref="TableResult"/>, or
    /// <see cref="ReportResult.Empty"/> when there is no data. A result over its shape's limits shows as an error, not truncated.
    /// </returns>
    public abstract Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken);

    /// <summary>Names the workspaces for a tile's settings; a widget without settings ignores them.</summary>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces.</returns>
    internal virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspacesWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetWorkspaces(cancellationToken);

    /// <summary>Loads the tile's data with the tile's settings; a widget without settings ignores them.</summary>
    /// <param name="context">The selected date range and filters.</param>
    /// <param name="properties">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The widget's result.</returns>
    internal virtual Task<ReportResult> LoadWithProperties(ReportContext context, object? properties, CancellationToken cancellationToken) =>
        Load(context, cancellationToken);
}
