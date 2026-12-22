namespace XperienceCommunity.Reporting;

/// <summary>
/// A report filter: a list of choices in the dashboard's Filters panel, of which a person picks one or more; none is "All". Register it with
/// <see cref="RegisterReportFilterAttribute{TFilter}"/>. Filters are created through dependency injection, scoped to the request.
/// </summary>
public abstract class ReportFilter
{
    /// <summary>
    /// Gives the filter's choices for one person. Called on every tile load that sends a value for the filter: a value that isn't one of
    /// that person's choices is refused before any data source or widget sees it.
    /// </summary>
    /// <param name="context">Who the choices are for; a filter whose choices are the same for everyone ignores it.</param>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>The choices in display order.</returns>
    public abstract Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken);
}
