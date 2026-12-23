using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.DataEngine;
using CMS.Membership;
using CMS.Membership.Internal;
using CMS.Websites;
using CMS.Websites.Internal;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Tells whether a user may see everything in a channel.</summary>
internal interface IChannelAccess
{
    /// <summary>Tells whether a user may see everything in a channel. Reads the database.</summary>
    /// <param name="user">The user.</param>
    /// <param name="channelId">The channel.</param>
    /// <returns>True when they may; false also for a channel that no longer exists.</returns>
    public Task<bool> CanViewAll(UserInfo user, int channelId);

    /// <summary>Tells whether a user has a permission in the application of a channel. Reads the channel's application.</summary>
    /// <param name="user">The user.</param>
    /// <param name="channelId">The channel, which must exist.</param>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when they have it.</returns>
    public Task<bool> HasPermission(UserInfo user, int channelId, string permission);

    /// <summary>Lists the channels of a type. Reads the database.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Their IDs.</returns>
    public Task<IReadOnlyList<int>> GetChannels(ChannelType type);
}

/// <summary>Reads a user's access to a channel from Kentico: the permissions of the channel's application, and those of the pages of a website channel.</summary>
/// <param name="channels">Reads channels.</param>
/// <param name="websiteChannels">Reads website channels.</param>
/// <param name="applications">Names the application of a channel.</param>
/// <param name="permissions">Evaluates application permissions of a user.</param>
/// <param name="pagePermissions">Reads the sets of page permissions; pages without one of their own inherit their parent's.</param>
/// <param name="pageRoles">Reads which roles a set of page permissions names.</param>
/// <param name="userRoles">Reads the roles of users.</param>
internal sealed class ChannelAccess(
    IInfoProvider<ChannelInfo> channels,
    IInfoProvider<WebsiteChannelInfo> websiteChannels,
    IDynamicChannelApplicationDescriptorProvider applications,
    IApplicationPermissionEvaluator permissions,
    IInfoProvider<WebPageAclInfo> pagePermissions,
    IInfoProvider<WebPageAclRoleInfo> pageRoles,
    IInfoProvider<UserRoleInfo> userRoles) : IChannelAccess
{
    /// <summary>The permission of a website channel that always comes with full access to its pages.</summary>
    private const string ManagePermissions = "ManagePermissions";

    /// <inheritdoc />
    public async Task<bool> CanViewAll(UserInfo user, int channelId)
    {
        if (await channels.GetAsync(channelId) is not { } channel)
        {
            return false;
        }

        if (user.IsAdministrator())
        {
            return true;
        }

        return await HasPermission(user, channelId, SystemPermissions.VIEW)
            && (channel.ChannelType != ChannelType.Website || await HasPermission(user, channelId, ManagePermissions) || await CanReadAllPages(user.UserID, channelId));
    }

    /// <inheritdoc />
    public async Task<bool> HasPermission(UserInfo user, int channelId, string permission) =>
        permissions.Evaluate(new ApplicationPermissionEvaluationContext { ApplicationName = (await applications.Get(channelId)).ApplicationName, PermissionName = permission, User = user });

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetChannels(ChannelType type) =>
        [.. (await channels.Get()
            .WhereEquals(nameof(ChannelInfo.ChannelType), type.ToString())
            .Column(nameof(ChannelInfo.ChannelID))
            .GetEnumerableTypedResultAsync())
            .Select(channel => channel.ChannelID)];

    /// <summary>Tells whether one of the user's roles has the Read permission in every set of page permissions of a website channel. Reads the database.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="channelId">The channel.</param>
    /// <returns>True when no page is closed to the user.</returns>
    private async Task<bool> CanReadAllPages(int userId, int channelId) =>
        !(await pagePermissions.Get()
            .WhereIn(nameof(WebPageAclInfo.WebPageAclWebsiteChannelID), websiteChannels.Get()
                .WhereEquals(nameof(WebsiteChannelInfo.WebsiteChannelChannelID), channelId)
                .Column(nameof(WebsiteChannelInfo.WebsiteChannelID)))
            .WhereNotIn(nameof(WebPageAclInfo.WebPageAclID), pageRoles.Get()
                .Source(source => source.InnerJoin<WebPageAclRolePermissionInfo>(
                    nameof(WebPageAclRoleInfo.WebPageAclRoleID), nameof(WebPageAclRolePermissionInfo.WebPageAclRolePermissionWebPageAclRoleID)))
                .WhereIn(nameof(WebPageAclRoleInfo.WebPageAclRoleRoleID), userRoles.Get()
                    .WhereEquals(nameof(UserRoleInfo.UserID), userId)
                    .Column(nameof(UserRoleInfo.RoleID)))
                .WhereEquals(nameof(WebPageAclRolePermissionInfo.WebPageAclRolePermissionPermissionName), WebPageAclPermissions.READ)
                .Column(nameof(WebPageAclRoleInfo.WebPageAclRoleWebPageAclID)))
            .Column(nameof(WebPageAclInfo.WebPageAclID))
            .TopN(1)
            .GetEnumerableTypedResultAsync())
        .Any();
}
