using CMS.Membership;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Tells who can be chosen to see a dashboard or one of its views. Whether the user may choose is checked by the callers.</summary>
/// <param name="audience">Reads the administration's roles and users.</param>
internal sealed class AudienceChoices(IDashboardAudience audience)
{
    /// <summary>Lists who can be chosen: every role, and everyone who can open the application except administrators, who see every dashboard anyway.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The roles and users by name.</returns>
    public async Task<ViewPeople> List(CancellationToken cancellationToken)
    {
        var users = (await audience.ListUsers(cancellationToken))
            .Where(user => !user.IsAdministrator && audience.HasPermission(user.Id, SystemPermissions.VIEW))
            .Select(user => new ViewPerson(user.Id, user.Name));
        return new ViewPeople(
            [.. (await audience.ListRoles(cancellationToken)).OrderBy(role => role.Name, StringComparer.CurrentCultureIgnoreCase)],
            [.. users.OrderBy(user => user.Name, StringComparer.CurrentCultureIgnoreCase)]);
    }

    /// <summary>Leaves out of a submitted audience the roles and users that don't exist.</summary>
    /// <param name="wanted">The audience, from the browser.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The audience to store; without roles and users when it isn't restricted.</returns>
    public async Task<SheetAudience> Check(SheetAudience wanted, CancellationToken cancellationToken) => wanted.IsRestricted
        ? new SheetAudience(true,
            [.. wanted.Roles.Intersect((await audience.ListRoles(cancellationToken)).Select(role => role.Id))],
            [.. wanted.Users.Intersect((await audience.ListUsers(cancellationToken)).Select(user => user.Id))])
        : SheetAudience.Everyone;
}
