namespace XperienceCommunity.Reporting;

/// <summary>
/// A report filter: a single-select drop-down in the dashboard's Filters panel, with an "All" choice added by the library. Register it with
/// <see cref="RegisterReportFilterAttribute{TFilter}"/>. Filters are created through dependency injection, scoped to the request.
/// </summary>
public abstract class ReportFilter
{
    /// <summary>
    /// Gives the filter's choices. Called on every tile load that sends a value for the filter: a value that isn't one of the
    /// choices is refused before any widget sees it.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>The choices in display order.</returns>
    public abstract Task<IReadOnlyList<ReportFilterOption>> GetOptions(CancellationToken cancellationToken);
}
