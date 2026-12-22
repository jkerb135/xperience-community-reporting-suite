namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source with settings that marketers edit per tile, for example which form to read. The settings form is drawn by Kentico from the
/// editing component attributes on <typeparamref name="TSettings"/>'s properties. Register it with <see cref="RegisterReportDataSourceAttribute{TSource}"/>.
/// </summary>
/// <typeparam name="TSettings">The settings class. Its property initializers are the defaults of a new tile, and of fields a saved tile lacks.</typeparam>
public abstract class ReportDataSource<TSettings> : ReportDataSource
    where TSettings : class, IReportSettings, new()
{
    /// <summary>Gives the detail columns of the Rows view for a tile's settings, for example the chosen form's fields.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns; none by default.</returns>
    public virtual Task<IReadOnlyList<ReportColumn>> GetRowColumns(TSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([]);

    /// <summary>
    /// Names the workspaces the data source reads from with a tile's settings, for example the workspace of the chosen form. Called on every load,
    /// before the cache; a user who can't view all of them gets no data.
    /// </summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces; none by default, so only the registration's permission is checked.</returns>
    public virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(TSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([]);

    /// <summary>
    /// Tells whether a tile with these settings reads one of the filters the data source declares, for example a Form filter only for a tile
    /// that counts form submissions. A filter a tile doesn't read isn't sent to its query, and the tile says it isn't filtered by it.
    /// </summary>
    /// <param name="filterIdentifier">The identifier of a filter the data source declares.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>True by default: every tile reads every declared filter.</returns>
    public virtual bool ReadsFilter(string filterIdentifier, TSettings settings) => true;

    /// <summary>Answers a query with a tile's settings.</summary>
    /// <param name="query">What to read. Every identifier in it is one the source described or gave as a row column.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>Exactly the query's <see cref="ReportQuery.ResultColumns"/> and at most <see cref="ReportQuery.Limit"/> rows.</returns>
    public abstract Task<ReportRows> Query(ReportQuery query, TSettings settings, CancellationToken cancellationToken);

    /// <summary>Gives the row columns for default settings.</summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns.</returns>
    public sealed override Task<IReadOnlyList<ReportColumn>> GetRowColumns(CancellationToken cancellationToken) =>
        GetRowColumns(new TSettings(), cancellationToken);

    /// <summary>Names the workspaces for default settings.</summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces.</returns>
    public sealed override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) =>
        GetWorkspaces(new TSettings(), cancellationToken);

    /// <summary>Answers a query with default settings.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The source's answer.</returns>
    public sealed override Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken) =>
        Query(query, new TSettings(), cancellationToken);

    /// <inheritdoc />
    internal override Task<IReadOnlyList<ReportColumn>> GetRowColumnsWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetRowColumns(settings as TSettings ?? new TSettings(), cancellationToken);

    /// <inheritdoc />
    internal override Task<IReadOnlyList<ReportWorkspace>> GetWorkspacesWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetWorkspaces(settings as TSettings ?? new TSettings(), cancellationToken);

    /// <inheritdoc />
    internal override bool ReadsFilterWithSettings(string filterIdentifier, object? settings) =>
        ReadsFilter(filterIdentifier, settings as TSettings ?? new TSettings());

    /// <inheritdoc />
    internal override Task<ReportRows> QueryWithSettings(ReportQuery query, object? settings, CancellationToken cancellationToken) =>
        Query(query, settings as TSettings ?? new TSettings(), cancellationToken);
}
