using CMS.Membership;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Lets people list the records behind a number of a data source or widget, and names the permission of a Kentico application they need for it:
/// <c>[RecordsPermission(MembersApplication.IDENTIFIER)]</c>. Without the attribute nobody can, because seeing a dashboard isn't enough to see
/// who its numbers count. Repeat it to ask for several permissions, all of which are then needed. A derived class doesn't inherit it.
/// Whatever it names, people also need to be able to view every workspace and channel that <c>GetWorkspaces</c> returns.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class RecordsPermissionAttribute : Attribute
{
    /// <summary>Asks for no permission besides viewing every workspace and channel that <c>GetWorkspaces</c> returns. When it returns none, nobody can list the records.</summary>
    public RecordsPermissionAttribute()
    {
    }

    /// <summary>Asks for a permission in the application that holds the records.</summary>
    /// <param name="application">
    /// The identifier of an application of Kentico or of your own, such as <c>OrdersApplication.IDENTIFIER</c>. For one whose permissions are given per
    /// workspace, such as Forms, the permission is needed in every workspace of it that <c>GetWorkspaces</c> returns. For one Kentico creates for each
    /// channel, such as <c>EmailChannelApplication.IDENTIFIER</c>, it is needed in every channel of that type. While no application is registered
    /// under the identifier, a warning is logged at startup and nobody can list the records.
    /// </param>
    public RecordsPermissionAttribute(string application) => Application = application ?? string.Empty;

    /// <summary>Gets the identifier of the application; null when only the workspaces and channels count.</summary>
    public string? Application { get; }

    /// <summary>Gets or sets the permission's name: View unless set, or any other the application declares.</summary>
    public string Permission { get; set; } = SystemPermissions.VIEW;

    /// <summary>
    /// Gets or sets with which contact model the attribute counts, for people whose records are in another application with Customer Data Platform.
    /// Always by default. When none of a class's attributes counts, nobody can list the records.
    /// </summary>
    public ReportAvailability Availability { get; set; }
}
