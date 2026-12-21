using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Checks the workspaces and channels tiles read from against the signed-in user.</summary>
/// <param name="permissions">Evaluates the user's access to a workspace.</param>
/// <param name="channels">Tells what a user may see in a channel.</param>
/// <param name="users">Gives the signed-in user.</param>
internal sealed class WorkspaceAccess(IWorkspacePermissionEvaluator permissions, IChannelAccess channels, IAuthenticatedUserAccessor users)
{
    /// <summary>Tells whether the signed-in user may view an application's data in a workspace, or everything in a channel.</summary>
    /// <param name="workspace">The application and workspace, or the channel.</param>
    /// <returns>True when the user has the permissions; false for a channel when nobody is signed in.</returns>
    public async Task<bool> CanView(ReportWorkspace workspace) => workspace is ReportChannel channel
        ? await users.Get() is { } user && await channels.CanViewAll(user, channel.ChannelId)
        : (await permissions.Evaluate(WorkspaceDataPermissions.VIEW, workspace.ApplicationType, workspace.WorkspaceId)).Succeeded;
}
