using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Decides which dashboards the signed-in user can open: shared ones, and those of a workspace the user can view in Content hub or in Forms.
/// Every page of a dashboard asks it before anything else. The permissions of the Dashboards application are checked separately.
/// </summary>
/// <param name="store">Reads dashboards and workspaces.</param>
/// <param name="permissions">Evaluates the user's access to a workspace; administrators have access to all.</param>
internal sealed class DashboardAccess(ITileStore store, IWorkspacePermissionEvaluator permissions)
{
    /// <summary>Answers for a dashboard that is gone and, so that nobody can find out which dashboards exist, for one the user can't open.</summary>
    internal const string MissingMessage = "This dashboard no longer exists.";

    /// <summary>Gives the access that opens the dashboards of a workspace. Having one of these is enough.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <returns>The applications in that workspace.</returns>
    public static IReadOnlyList<ReportWorkspace> OpenedBy(int workspaceId) =>
        [new(typeof(ContentHubApplication), workspaceId), new(typeof(FormsApplication), workspaceId)];

    /// <summary>Decides whether a user, signed in or not, can open a dashboard, including the permission of the Dashboards application.</summary>
    /// <param name="audience">What each user may see.</param>
    /// <param name="userId">The user.</param>
    /// <param name="workspaceId">The dashboard's workspace; null for a shared dashboard.</param>
    /// <returns>True when the user can open it.</returns>
    public static bool CanOpen(IDashboardAudience audience, int userId, int? workspaceId) =>
        audience.HasPermission(userId, SystemPermissions.VIEW)
        && (workspaceId is not { } id || OpenedBy(id).Any(access => audience.CanView(userId, access)));

    /// <summary>Reads a dashboard the user can open.</summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard; null when it doesn't exist or the user can't open it.</returns>
    public async Task<StoredDashboard?> Find(int dashboardId, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard && await CanOpen(dashboard) ? dashboard : null;

    /// <summary>Reads every dashboard the user can open.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name, each with its number of tiles.</returns>
    public async Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> List(CancellationToken cancellationToken)
    {
        var visible = new List<(StoredDashboard Dashboard, int TileCount)>();
        foreach (var item in await store.ListDashboards(cancellationToken))
        {
            if (await CanOpen(item.Dashboard))
            {
                visible.Add(item);
            }
        }

        return visible;
    }

    /// <summary>Reads the workspaces the user can put a dashboard in.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces by display name.</returns>
    public async Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken)
    {
        var viewable = new List<StoredWorkspace>();
        foreach (var workspace in await store.ListWorkspaces(cancellationToken))
        {
            if (await CanView(workspace.Id))
            {
                viewable.Add(workspace);
            }
        }

        return viewable;
    }

    /// <summary>Tells whether the user can open a dashboard.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <returns>True for a shared dashboard, and for one in a workspace the user can view.</returns>
    private async Task<bool> CanOpen(StoredDashboard dashboard) => dashboard.WorkspaceId is not { } workspaceId || await CanView(workspaceId);

    /// <summary>Tells whether the user can view a workspace in one of the applications.</summary>
    /// <param name="workspaceId">The workspace. For one that no longer exists only administrators get true.</param>
    /// <returns>True when the user can.</returns>
    private async Task<bool> CanView(int workspaceId)
    {
        foreach (var access in OpenedBy(workspaceId))
        {
            if (await permissions.CanView(access))
            {
                return true;
            }
        }

        return false;
    }
}
