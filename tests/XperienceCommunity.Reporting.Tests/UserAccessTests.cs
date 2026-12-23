using CMS.DataEngine;
using CMS.Membership;
using CMS.Membership.Internal;
using CMS.Workspaces.Internal;

using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What the library reads from Kentico about a user other than through the session.</summary>
public class UserAccessTests
{
    // Bug: sending yourself a report and saving a subscription failed with a server error, because they ask about the user before anything listed the users.
    // Bug: an account that was disabled, or lost its access to the administration, still counts as someone who may see dashboards.
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public async Task A_user_nobody_listed_has_their_own_access_while_they_can_sign_in(bool isEnabled, bool hasAdministration, bool expected)
    {
        var audience = Audience(new FakeUser(5, isEnabled, hasAdministration));

        Assert.Equal(expected, audience.HasPermission(5, SystemPermissions.VIEW));
        Assert.Equal(expected, audience.CanOpenUsers(5));
        Assert.Equal(expected, await audience.CanView(5, new ReportWorkspace(typeof(UsersApplication), 1)));
        Assert.Equal(expected, await audience.CanView(5, new ReportChannel(1)));
    }

    // Bug: asking about a user deleted in the meantime fails with an exception instead of answering no.
    [Fact]
    public async Task A_deleted_user_has_no_access()
    {
        var audience = Audience();

        Assert.False(audience.HasPermission(5, SystemPermissions.VIEW));
        Assert.False(await audience.CanView(5, new ReportWorkspace(typeof(UsersApplication), 1)));
    }

    /// <summary>Creates the audience of a site whose permission checks grant everything.</summary>
    /// <param name="users">The site's users.</param>
    /// <returns>The audience.</returns>
    private static DashboardAudience Audience(params UserInfo[] users)
    {
        var granting = new GrantingEvaluators();
        return new DashboardAudience(new FakeUsers(users), null!, granting, granting, granting, null!);
    }

    /// <summary>A user whose values are set without Kentico's data layer, which needs a database.</summary>
    /// <param name="id">The ID.</param>
    /// <param name="isEnabled">Whether the account is enabled.</param>
    /// <param name="hasAdministration">Whether the user may sign in to the administration.</param>
    private sealed class FakeUser(int id, bool isEnabled, bool hasAdministration) : UserInfo
    {
        /// <inheritdoc />
        public override int UserID { get => id; set => throw new NotSupportedException(); }

        /// <inheritdoc />
        public override bool UserEnabled { get => isEnabled; set => throw new NotSupportedException(); }

        /// <inheritdoc />
        public override bool UserAdministrationAccess { get => hasAdministration; set => throw new NotSupportedException(); }
    }

    /// <summary>The users in the database.</summary>
    /// <param name="users">The users.</param>
    private sealed class FakeUsers(UserInfo[] users) : IInfoProvider<UserInfo>, IInfoByIdProvider<UserInfo>
    {
        /// <inheritdoc />
        public UserInfo Get(int id) => users.FirstOrDefault(user => user.UserID == id)!;

        /// <inheritdoc />
        public Task<UserInfo> GetAsync(int id, CancellationToken? cancellationToken = null) => Task.FromResult(Get(id));

        /// <inheritdoc />
        public ObjectQuery<UserInfo> Get() => throw new NotSupportedException();

        /// <inheritdoc />
        public void Set(UserInfo info) => throw new NotSupportedException();

        /// <inheritdoc />
        public Task SetAsync(UserInfo info, CancellationToken? cancellationToken = null) => throw new NotSupportedException();

        /// <inheritdoc />
        public void Delete(UserInfo info) => throw new NotSupportedException();

        /// <inheritdoc />
        public Task DeleteAsync(UserInfo info, CancellationToken? cancellationToken = null) => throw new NotSupportedException();
    }

    /// <summary>Permission checks that grant everything to whoever they are asked about.</summary>
    private sealed class GrantingEvaluators : IApplicationPermissionEvaluator, IWorkspaceDataPermissionEvaluator, IChannelAccess
    {
        /// <inheritdoc />
        public bool Evaluate(ApplicationPermissionEvaluationContext context) => true;

        /// <inheritdoc />
        public bool EvaluateApplicationPermission(string permissionName, string applicationName, UserInfo user) => true;

        /// <inheritdoc />
        public bool EvaluateApplicationPermission(string permissionName, string applicationName, int workspaceId, UserInfo user) => true;

        /// <inheritdoc />
        public Task<IReadOnlySet<int>> EvaluateApplicationPermissionForRoles(string permission, string applicationIdentifier, int workspaceId, IReadOnlyCollection<int> requestedRoleIds, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public Task<bool> CanViewAll(UserInfo user, int channelId) => Task.FromResult(true);

        /// <inheritdoc />
        public Task<bool> HasPermission(UserInfo user, int channelId, string permission) => Task.FromResult(true);

        /// <inheritdoc />
        public Task<IReadOnlyList<int>> GetChannels(CMS.ContentEngine.ChannelType type) => throw new NotSupportedException();
    }
}
