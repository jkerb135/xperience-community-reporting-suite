namespace XperienceCommunity.Reporting;

/// <summary>
/// A report widget with settings that admin users edit per tile. The settings form is drawn by Kentico from the editing component
/// attributes on <typeparamref name="TProperties"/>'s properties. Register it with <see cref="RegisterReportWidgetAttribute{TWidget}"/>.
/// </summary>
/// <typeparam name="TProperties">The settings class. Its property initializers are the defaults of a new tile, and of fields a saved tile lacks.</typeparam>
public abstract class ReportWidget<TProperties> : ReportWidget
    where TProperties : class, IReportWidgetProperties, new()
{
    /// <summary>
    /// Names the workspaces the widget reads from with a tile's settings, for example the workspace of the chosen form. Called on every load,
    /// before the cache; a user who can't view all of them gets no data.
    /// </summary>
    /// <param name="properties">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces; none by default, so only the registration's permission is checked.</returns>
    public virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(TProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([]);

    /// <summary>Loads the tile's data for the selected range and filters, with the tile's settings.</summary>
    /// <param name="context">The selected date range, its previous period, and the values of the filters the widget declared.</param>
    /// <param name="properties">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>
    /// A <see cref="KpiResult"/>, <see cref="SeriesResult"/>, <see cref="BreakdownResult"/>, <see cref="GroupedResult"/>, <see cref="TableResult"/> or <see cref="TextResult"/>, or
    /// <see cref="ReportResult.Empty"/> when there is no data. A result over its shape's limits shows as an error, not truncated.
    /// </returns>
    public abstract Task<ReportResult> Load(ReportContext context, TProperties properties, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the records behind a number, bar, slice or point that has a <c>RecordsKey</c>, with the tile's settings. Called only for people with the
    /// permissions of the <see cref="RecordsPermissionAttribute"/>, which a widget that overrides this needs. The result isn't cached.
    /// </summary>
    /// <param name="context">The filters the tile was loaded with, and its range; for a point of a line, only the point's period.</param>
    /// <param name="recordsKey">The <c>RecordsKey</c> of what the user selected. It comes from the browser, so check it, and pass it on only as a parameter.</param>
    /// <param name="properties">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>At most <see cref="TableResult.MaxRows"/> rows, or one more to say that there are others.</returns>
    /// <exception cref="NotSupportedException">When the widget doesn't override it.</exception>
    public virtual Task<TableResult> LoadRecords(ReportContext context, string recordsKey, TProperties properties, CancellationToken cancellationToken) =>
        throw new NotSupportedException($"{GetType()} doesn't list records.");

    /// <summary>Gives the records with default settings.</summary>
    /// <param name="context">The filters and range.</param>
    /// <param name="recordsKey">The key of what the user selected.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The records.</returns>
    public sealed override Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CancellationToken cancellationToken) =>
        LoadRecords(context, recordsKey, new TProperties(), cancellationToken);

    /// <inheritdoc />
    internal override Task<TableResult> LoadRecordsWithProperties(ReportContext context, string recordsKey, object? properties, CancellationToken cancellationToken) =>
        LoadRecords(context, recordsKey, properties as TProperties ?? new TProperties(), cancellationToken);

    /// <summary>Names the workspaces for default settings.</summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces.</returns>
    public sealed override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) =>
        GetWorkspaces(new TProperties(), cancellationToken);

    /// <summary>Loads the tile's data with default settings.</summary>
    /// <param name="context">The selected date range and filters.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The widget's result.</returns>
    public sealed override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) =>
        Load(context, new TProperties(), cancellationToken);

    /// <inheritdoc />
    internal override Task<IReadOnlyList<ReportWorkspace>> GetWorkspacesWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetWorkspaces(settings as TProperties ?? new TProperties(), cancellationToken);

    /// <inheritdoc />
    internal override Task<ReportResult> LoadWithProperties(ReportContext context, object? properties, CancellationToken cancellationToken) =>
        Load(context, properties as TProperties ?? new TProperties(), cancellationToken);
}
