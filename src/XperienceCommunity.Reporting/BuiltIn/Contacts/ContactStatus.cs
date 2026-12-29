using CMS.ContactManagement;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Whether the site knows who a contact is, as of now: Kentico doesn't store when a contact became known. The values are stored in views and
/// dashboards.
/// </summary>
internal static class ContactStatus
{
    /// <summary>The column with the status, in the tables that <see cref="ByEmail"/> or <see cref="ByProfile"/> was added to.</summary>
    public const string Column = "contactstatus.Value";

    /// <summary>The value of a contact with an email address, without Customer Data Platform.</summary>
    private const string Identified = "identified";

    /// <summary>The value of a contact whose profile is verified, with Customer Data Platform.</summary>
    private const string Verified = "verified";

    /// <summary>The value of every other contact.</summary>
    private const string Anonymous = "anonymous";

    /// <summary>Added to tables with the contact as <c>c</c>, gives the status without Customer Data Platform: known by email address.</summary>
    public const string ByEmail = $" CROSS APPLY (SELECT CASE WHEN NULLIF(c.{nameof(ContactInfo.ContactEmail)}, '') IS NULL"
        + $" THEN '{Anonymous}' ELSE '{Identified}' END AS Value) contactstatus";

    /// <summary>
    /// Added to tables with the contact as <c>c</c>, gives the status with Customer Data Platform: Kentico's own, which an email address alone
    /// doesn't change.
    /// </summary>
    public const string ByProfile = " CROSS APPLY (SELECT CASE WHEN EXISTS (SELECT 1"
        + $" FROM {CustomerDataPlatformNames.ProfileReferenceTable} statusreference"
        + $" INNER JOIN {CustomerDataPlatformNames.ProfileTable} statusprofile ON statusprofile.{CustomerDataPlatformNames.ProfileIdColumn}"
        + $" = statusreference.{CustomerDataPlatformNames.ProfileReferenceProfileIdColumn}"
        + $" WHERE statusreference.{CustomerDataPlatformNames.ProfileReferenceContactIdColumn} = c.{nameof(ContactInfo.ContactID)}"
        + $" AND statusprofile.{CustomerDataPlatformNames.ProfileIsVerifiedColumn} = 1)"
        + $" THEN '{Verified}' ELSE '{Anonymous}' END AS Value) contactstatus";

    /// <summary>Names a status.</summary>
    /// <param name="status">The value of <see cref="Column"/>.</param>
    /// <returns>The name, such as "Identified now".</returns>
    public static string NameOf(object status) => ReportingText.Get(status switch
    {
        Identified => "contactstatus.identified",
        Verified => "contactstatus.verified",
        _ => "contactstatus.anonymous",
    });
}
