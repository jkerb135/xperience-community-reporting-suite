using CMS.Membership;
using CMS.Membership.Internal;
using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Checks the workspaces, channels and applications tiles read from against the signed-in user.</summary>
/// <param name="permissions">Evaluates the user's access to a workspace.</param>
/// <param name="channels">Tells what a user may see in a channel.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="applications">Evaluates the user's permissions in an application; Kentico's public evaluator knows only the application of the open page.</param>
internal sealed class WorkspaceAccess(IWorkspacePermissionEvaluator permissions, IChannelAccess channels, IAuthenticatedUserAccessor users,
    IApplicationPermissionEvaluator applications)
{
    /// <summary>Tells whether the signed-in user may view an application's data in a workspace, or everything in a channel.</summary>
    /// <param name="workspace">The application and workspace, or the channel.</param>
    /// <returns>True when the user has the permissions; false for a channel when nobody is signed in.</returns>
    public async Task<bool> CanView(ReportWorkspace workspace) => workspace is ReportChannel channel
        ? await users.Get() is { } user && await channels.CanViewAll(user, channel.ChannelId)
        : (await permissions.Evaluate(WorkspaceDataPermissions.VIEW, workspace.ApplicationType, workspace.WorkspaceId)).Succeeded;

    /// <summary>
    /// Tells whether the signed-in user has a permission of any application. Kentico stores the permissions of some applications, such as Forms, only per
    /// workspace; when a tile reads workspaces of the application, the user needs the permission in each of them. Of an application Kentico creates for
    /// each channel, the user needs the permission in every channel the tile names, or else in every channel of its type, and to see everything in it.
    /// </summary>
    /// <param name="application">The application's identifier.</param>
    /// <param name="permission">The permission's name.</param>
    /// <param name="workspaces">The workspaces and channels the tile reads.</param>
    /// <returns>True when granted; false when nobody is signed in, or there is no channel of the application's type.</returns>
    public async Task<bool> HasPermission(string application, string permission, IReadOnlyList<ReportWorkspace> workspaces)
    {
        if (AdminApplications.ChannelTypeOf(application) is { } channelType)
        {
            return await users.Get() is { } reader && await HasPermissionInChannels(reader,
                workspaces.OfType<ReportChannel>().Select(channel => channel.ChannelId).ToList() is { Count: > 0 } named ? named : await channels.GetChannels(channelType), permission);
        }

        var own = workspaces.Where(workspace => workspace is not ReportChannel
            && string.Equals(AdminApplications.IdentifierOf(workspace.ApplicationType), application, StringComparison.OrdinalIgnoreCase)).ToList();
        if (own.Count == 0)
        {
            return await users.Get() is { } user
                && applications.Evaluate(new ApplicationPermissionEvaluationContext { ApplicationName = application, PermissionName = permission, User = user });
        }

        foreach (var workspace in own)
        {
            if (!(await permissions.Evaluate(permission, workspace.ApplicationType, workspace.WorkspaceId)).Succeeded)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tells whether a user has a permission in every one of some channels, and sees everything in them.</summary>
    /// <param name="user">The user.</param>
    /// <param name="ids">The channels.</param>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when they do; false also without a channel.</returns>
    private async Task<bool> HasPermissionInChannels(UserInfo user, IReadOnlyList<int> ids, string permission)
    {
        foreach (int id in ids)
        {
            if (!await channels.CanViewAll(user, id) || !await channels.HasPermission(user, id, permission))
            {
                return false;
            }
        }

        return ids.Count > 0;
    }
}
