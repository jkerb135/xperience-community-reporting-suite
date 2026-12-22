namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source without settings: describes what marketers can measure and group by, and answers the queries built from their views.
/// Register it with <see cref="RegisterReportDataSourceAttribute{TSource}"/>. Data sources are created through dependency injection, scoped to
/// the request. Derive from <see cref="ReportDataSource{TSettings}"/> for one with settings, <see cref="SqlReportDataSource{TSettings}"/>
/// to let the library write the SQL, or <see cref="RowReportDataSource{TRow, TSettings}"/> to let it group rows loaded from anywhere.
/// </summary>
public abstract class ReportDataSource
{
    /// <summary>
    /// Describes the fields marketers can pick. Called once at startup on an instance created without its constructor, so it must use only
    /// the builder and static data, never injected services or instance fields.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public abstract void Describe(ReportDataSourceBuilder source);

    /// <summary>Gives the detail columns of the Rows view. Called on every load of a Rows view; only sources that call <see cref="ReportDataSourceBuilder.Rows"/> need it.</summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns; none by default.</returns>
    public virtual Task<IReadOnlyList<ReportColumn>> GetRowColumns(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([]);

    /// <summary>
    /// Names the workspaces the data source reads from. Called on every load, before the cache; a user who can't view all of them gets no data.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces; none by default, so only the registration's permission is checked.</returns>
    public virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([]);

    /// <summary>Answers a query.</summary>
    /// <param name="query">What to read. Every identifier in it is one the source described or gave as a row column.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>Exactly the query's <see cref="ReportQuery.ResultColumns"/> and at most <see cref="ReportQuery.Limit"/> rows.</returns>
    public abstract Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken);

    /// <summary>Gets whether the source's own code may apply filters; false when only the filters it describes with <c>FilterBy</c> narrow it.</summary>
    internal virtual bool HasOwnConditions => true;

    /// <summary>Names the workspaces for a tile's settings; a source without settings ignores them.</summary>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The workspaces.</returns>
    internal virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspacesWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetWorkspaces(cancellationToken);

    /// <summary>Gives the row columns for a tile's settings; a source without settings ignores them.</summary>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns.</returns>
    internal virtual Task<IReadOnlyList<ReportColumn>> GetRowColumnsWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetRowColumns(cancellationToken);

    /// <summary>Tells whether a tile with these settings reads one of the filters the data source declares; a source without settings reads them all.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <returns>True when the tile reads it.</returns>
    internal virtual bool ReadsFilterWithSettings(string filterIdentifier, object? settings) => true;

    /// <summary>Answers a query with a tile's settings; a source without settings ignores them.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The source's answer.</returns>
    internal virtual Task<ReportRows> QueryWithSettings(ReportQuery query, object? settings, CancellationToken cancellationToken) =>
        Query(query, cancellationToken);
}
