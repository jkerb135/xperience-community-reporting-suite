namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>The people who use the administration and what each may see, for telling editors who can't see a dashboard's tiles and for sending dashboards by email.</summary>
internal interface IDashboardAudience
{
    /// <summary>Lists the enabled users of the administration. Call it before asking about a user.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The users.</returns>
    Task<IReadOnlyList<AudienceUser>> ListUsers(CancellationToken cancellationToken);

    /// <summary>Lists the roles of the administration.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The roles.</returns>
    Task<IReadOnlyList<ViewPerson>> ListRoles(CancellationToken cancellationToken);

    /// <summary>Tells whether a listed user has a permission of the Dashboards application.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted.</returns>
    bool HasPermission(int userId, string permission);

    /// <summary>Tells whether a listed user may view an application's data in a workspace.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="workspace">The application and workspace.</param>
    /// <returns>True when granted.</returns>
    bool CanView(int userId, ReportWorkspace workspace);

    /// <summary>Tells whether a listed user may open the Users application, and so may see who the other users are.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <returns>True when granted.</returns>
    bool CanOpenUsers(int userId);

    /// <summary>Names a permission of the Dashboards application as Role management does.</summary>
    /// <param name="permission">The permission's name.</param>
    /// <returns>The text to show.</returns>
    string Describe(string permission);

    /// <summary>Names the access a workspace needs. Reads the database.</summary>
    /// <param name="workspace">The application and workspace.</param>
    /// <returns>The text to show.</returns>
    string Describe(ReportWorkspace workspace);
}

/// <summary>A user of the administration.</summary>
/// <param name="Id">The user's ID.</param>
/// <param name="Name">The name to show.</param>
/// <param name="IsAdministrator">Whether the user has every permission.</param>
/// <param name="Email">The email address; null or empty for none.</param>
internal sealed record AudienceUser(int Id, string Name, bool IsAdministrator, string? Email = null);
