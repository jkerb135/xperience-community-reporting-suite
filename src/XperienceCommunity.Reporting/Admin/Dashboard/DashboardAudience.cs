using System.Reflection;

using CMS.Core;
using CMS.DataEngine;
using CMS.Membership;
using CMS.Membership.Internal;
using CMS.Workspaces;
using CMS.Workspaces.Internal;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Reads users and their access from Kentico. Uses Kentico's internal evaluators, the only ones that take another user than the signed-in
/// one, so they are used only where nobody is signed in or another user is asked about.
/// </summary>
/// <param name="users">Reads users.</param>
/// <param name="roles">Reads roles.</param>
/// <param name="permissions">Evaluates application permissions of a user.</param>
/// <param name="workspacePermissions">Evaluates workspace permissions of a user.</param>
/// <param name="channels">Tells what a user may see in a channel.</param>
/// <param name="localization">Resolves names given as resource strings.</param>
internal sealed class DashboardAudience(
    IInfoProvider<UserInfo> users,
    IInfoProvider<RoleInfo> roles,
    IApplicationPermissionEvaluator permissions,
    IWorkspaceDataPermissionEvaluator workspacePermissions,
    IChannelAccess channels,
    ILocalizationService localization) : IDashboardAudience
{
    private Dictionary<int, UserInfo> listed = [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<AudienceUser>> ListUsers(CancellationToken cancellationToken)
    {
        listed = (await users.Get()
                .WhereTrue(nameof(UserInfo.UserEnabled))
                .WhereTrue(nameof(UserInfo.UserAdministrationAccess))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(user => user.UserID);
        return [.. listed.Values.Select(user => new AudienceUser(user.UserID, Name(user), user.IsAdministrator(), user.Email))];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ViewPerson>> ListRoles(CancellationToken cancellationToken) =>
        [.. (await roles.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).Select(role => new ViewPerson(role.RoleID, role.RoleDisplayName))];

    /// <inheritdoc />
    public bool HasPermission(int userId, string permission) => Evaluate(userId, DashboardsApplication.IDENTIFIER, permission);

    /// <inheritdoc />
    public async Task<bool> CanView(int userId, ReportWorkspace workspace) => Find(userId) is { } user
        && (workspace is ReportChannel channel
            ? await channels.CanViewAll(user, channel.ChannelId)
            : workspacePermissions.EvaluateApplicationPermission(WorkspaceDataPermissions.VIEW, Application(workspace).Identifier, workspace.WorkspaceId, user));

    /// <inheritdoc />
    public bool CanOpenUsers(int userId) => Evaluate(userId, UsersApplication.IDENTIFIER, SystemPermissions.VIEW);

    /// <inheritdoc />
    public string Describe(string permission)
    {
        // A site can declare permissions of its own on the application with page extenders.
        var declaring = AssemblyDiscoveryHelper.GetAssemblies(discoverableOnly: true)
            .SelectMany(assembly => assembly.GetCustomAttributes<PageExtenderAttribute>())
            .Select(extender => extender.ExtenderType)
            .Where(typeof(PageExtender<DashboardsApplication>).IsAssignableFrom)
            .Prepend(typeof(DashboardsApplication));
        string? name = declaring.SelectMany(type => type.GetCustomAttributes<UIPermissionAttribute>())
            .FirstOrDefault(declared => declared.Name == permission)?.DisplayName;
        return ReportingText.Get("access.permission", string.IsNullOrEmpty(name) ? permission : localization.LocalizeString(name));
    }

    /// <summary>Finds how an application is registered in the administration.</summary>
    /// <param name="workspace">The application and workspace.</param>
    /// <returns>The registration.</returns>
    /// <exception cref="InvalidOperationException">When the type isn't a registered application.</exception>
    private static UIApplicationAttribute Application(ReportWorkspace workspace) =>
        workspace.ApplicationType.Assembly.GetCustomAttributes<UIApplicationAttribute>().FirstOrDefault(application => application.Type == workspace.ApplicationType)
            ?? throw new InvalidOperationException($"{workspace.ApplicationType} isn't registered as an application in its own assembly.");

    /// <summary>Gives the name to show for a user: the full name with the user name, or the user name alone.</summary>
    /// <param name="user">The user.</param>
    /// <returns>The name.</returns>
    private static string Name(UserInfo user) =>
        $"{user.FirstName} {user.LastName}".Trim() is { Length: > 0 } fullName ? $"{fullName} ({user.UserName})" : user.UserName;

    /// <summary>Finds a user who can sign in to the administration. Reads Kentico when the users weren't listed.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <returns>The user; null when they are gone, disabled or without access to the administration.</returns>
    private UserInfo? Find(int userId) =>
        listed.TryGetValue(userId, out var user) ? user : users.Get(userId) is { UserEnabled: true, UserAdministrationAccess: true } found ? found : null;

    /// <summary>Asks Kentico whether a user has an application permission.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="application">The application's identifier.</param>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted; false for someone who can't sign in to the administration.</returns>
    private bool Evaluate(int userId, string application, string permission) => Find(userId) is { } user
        && permissions.Evaluate(new ApplicationPermissionEvaluationContext { ApplicationName = application, PermissionName = permission, User = user });
}
