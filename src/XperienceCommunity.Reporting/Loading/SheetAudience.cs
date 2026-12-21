namespace XperienceCommunity.Reporting.Loading;

/// <summary>Who can see a whole dashboard, or one of its views. Administrators always can.</summary>
/// <param name="IsRestricted">Whether only the roles and users can; otherwise everyone who can open the application and has access to the dashboard's workspace.</param>
/// <param name="Roles">The IDs of the roles. A role that no longer exists has no effect.</param>
/// <param name="Users">The IDs of the users. A user who no longer exists has no effect.</param>
internal sealed record SheetAudience(bool IsRestricted, IReadOnlyList<int> Roles, IReadOnlyList<int> Users)
{
    /// <summary>Gets the audience of a dashboard or view nobody restricted.</summary>
    public static SheetAudience Everyone { get; } = new(false, [], []);

    /// <summary>Gets whether anyone but administrators can see it.</summary>
    public bool HasPeople => !IsRestricted || Roles.Count + Users.Count > 0;

    /// <summary>Tells whether a person is named, themselves or through a role.</summary>
    /// <param name="userId">The person's ID.</param>
    /// <param name="roles">The IDs of the person's roles.</param>
    /// <returns>True when they are; always false when it isn't restricted.</returns>
    public bool Names(int userId, IReadOnlyCollection<int> roles) => IsRestricted && (Users.Contains(userId) || Roles.Any(roles.Contains));
}
