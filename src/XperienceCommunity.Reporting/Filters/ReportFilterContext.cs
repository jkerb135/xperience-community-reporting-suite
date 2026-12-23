namespace XperienceCommunity.Reporting;

/// <summary>
/// Who a filter's choices and limits are for: the signed-in user on a dashboard, or the recipient of a scheduled email. Lets a filter offer only what
/// that person may view, for example the values of the workspaces they can open.
/// </summary>
/// <param name="userId">The person's user ID (<c>UserInfo.UserID</c>).</param>
/// <param name="canView">Tells whether the person may view an application's data in a workspace.</param>
public sealed class ReportFilterContext(int userId, Func<ReportWorkspace, Task<bool>> canView)
{
    /// <summary>Gets the person's user ID (<c>UserInfo.UserID</c>). Use it instead of asking who is signed in: a scheduled email has nobody signed in.</summary>
    public int UserId { get; } = userId;

    /// <summary>Tells whether the person may view an application's data in a workspace.</summary>
    /// <param name="workspace">The application and the workspace.</param>
    /// <returns>True when they may.</returns>
    public Task<bool> CanView(ReportWorkspace workspace) => canView(workspace);
}
