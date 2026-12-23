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
    /// A <see cref="KpiResult"/>, <see cref="SeriesResult"/>, <see cref="BreakdownResult"/>, <see cref="GroupedResult"/>, <see cref="TableResult"/> or <see cref="TextResult"/>, or
    /// <see cref="ReportResult.Empty"/> when there is no data. A result over its shape's limits shows as an error, not truncated.
    /// </returns>
    public abstract Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the records behind a number, bar, slice or point that has a <c>RecordsKey</c>. Called only for people with the permissions of the
    /// <see cref="RecordsPermissionAttribute"/>, which a widget that overrides this needs. The result isn't cached.
    /// </summary>
    /// <param name="context">The filters the tile was loaded with, and its range; for a point of a line, only the point's period.</param>
    /// <param name="recordsKey">The <c>RecordsKey</c> of what the user selected. It comes from the browser, so check it, and pass it on only as a parameter.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>At most <see cref="TableResult.MaxRows"/> rows, or one more to say that there are others.</returns>
    /// <exception cref="NotSupportedException">When the widget doesn't override it.</exception>
    public virtual Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CancellationToken cancellationToken) =>
        throw new NotSupportedException($"{GetType()} doesn't list records.");

    /// <summary>Gives the records with the tile's settings; a widget without settings ignores them.</summary>
    /// <param name="context">The filters and range.</param>
    /// <param name="recordsKey">The key of what the user selected.</param>
    /// <param name="properties">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The records.</returns>
    internal virtual Task<TableResult> LoadRecordsWithProperties(ReportContext context, string recordsKey, object? properties, CancellationToken cancellationToken) =>
        LoadRecords(context, recordsKey, cancellationToken);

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
