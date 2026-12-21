namespace XperienceCommunity.Reporting;

/// <summary>
/// Who a filter's choices are for: the signed-in user on a dashboard, or the recipient of a scheduled email. Lets a filter offer only what
/// that person may view, for example the forms of the workspaces they can open.
/// </summary>
/// <param name="canView">Tells whether the person may view an application's data in a workspace.</param>
public sealed class ReportFilterContext(Func<ReportWorkspace, Task<bool>> canView)
{
    /// <summary>Tells whether the person may view an application's data in a workspace.</summary>
    /// <param name="workspace">The application and the workspace.</param>
    /// <returns>True when they may.</returns>
    public Task<bool> CanView(ReportWorkspace workspace) => canView(workspace);
}
