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

    /// <summary>
    /// Limits which of the filter's values one person may see, on every tile that reads the filter. Called on every load of such a tile, also
    /// at "All" and when the dashboard doesn't have the filter, and when the filter's choices are listed, which are narrowed to these values. When this
    /// throws, nothing is shown: the tile gives an error, or the page that lists the choices doesn't open.
    /// </summary>
    /// <param name="context">Whom the limit is for.</param>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>The values the person may see, compared exactly; none hides the data from them. Null, the default, for no limit.</returns>
    public virtual Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>?>(null);

    /// <summary>
    /// Names the workspaces and channels the data of some of the filter's values belongs to. Editors are warned about people who see totals of
    /// workspaces or channels they can't view. Where a view or a tile always uses some values, or a person is limited to some, this tells which of
    /// the tile's workspaces of the same application are left.
    /// It decides nothing about who sees what.
    /// </summary>
    /// <param name="values">Values the filter gave as choices; some may no longer exist.</param>
    /// <param name="cancellationToken">Canceled when the time limit is reached or the request ends.</param>
    /// <returns>The workspaces and channels, a channel as a <see cref="ReportChannel"/>. None, the default, when values don't belong to any: then every one the tile reads counts.</returns>
    public virtual Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([]);
}
