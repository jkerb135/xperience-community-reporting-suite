namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source without settings: describes what marketers can measure and group by, and answers the queries built from their views.
/// Register it with <see cref="RegisterReportDataSourceAttribute{TSource}"/>. Data sources are created through dependency injection, scoped to
/// the request. Derive from <see cref="ReportDataSource{TSettings}"/> for one with settings, or <see cref="SqlReportDataSource{TSettings}"/>
/// to let the library write the SQL.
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

    /// <summary>Answers a query.</summary>
    /// <param name="query">What to read. Every identifier in it is one the source described or gave as a row column.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>Exactly the query's <see cref="ReportQuery.ResultColumns"/> and at most <see cref="ReportQuery.Limit"/> rows.</returns>
    public abstract Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken);

    /// <summary>Gives the row columns for a tile's settings; a source without settings ignores them.</summary>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns.</returns>
    internal virtual Task<IReadOnlyList<ReportColumn>> GetRowColumnsWithSettings(object? settings, CancellationToken cancellationToken) =>
        GetRowColumns(cancellationToken);

    /// <summary>Answers a query with a tile's settings; a source without settings ignores them.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The source's answer.</returns>
    internal virtual Task<ReportRows> QueryWithSettings(ReportQuery query, object? settings, CancellationToken cancellationToken) =>
        Query(query, cancellationToken);
}
