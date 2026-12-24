using XperienceCommunity.Reporting.Loading;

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

    /// <summary>Gets the person with their access to dashboards, for a filter whose choices come from a dashboard's tiles; null for a context created elsewhere.</summary>
    internal ReportViewer? Viewer { get; init; }

    /// <summary>Gets whether the choices are only to name values already in use, so what the person can't see counts too.</summary>
    internal bool IsForNames { get; init; }

    /// <summary>Gets what is canceled when the time for reading the choices of several filters together is up; never by default.</summary>
    internal CancellationToken TimeUp { get; init; }

    /// <summary>Gives the same person with a time limit for reading choices.</summary>
    /// <param name="timeUp">Canceled when the time is up.</param>
    /// <returns>The context.</returns>
    internal ReportFilterContext Until(CancellationToken timeUp) => new(UserId, canView) { Viewer = Viewer, IsForNames = IsForNames, TimeUp = timeUp };

    /// <summary>Tells whether the person may view an application's data in a workspace.</summary>
    /// <param name="workspace">The application and the workspace.</param>
    /// <returns>True when they may.</returns>
    public Task<bool> CanView(ReportWorkspace workspace) => canView(workspace);
}
