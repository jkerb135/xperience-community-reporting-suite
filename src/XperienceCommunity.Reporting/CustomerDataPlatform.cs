// Customer Data Platform's API is experimental (KXE0006), and this file is the only place in the library that reads it.
#pragma warning disable KXE0006

using CMS.ContactManagement;

using Microsoft.Extensions.Options;

namespace XperienceCommunity.Reporting;

/// <summary>Tells whether Kentico's Customer Data Platform is on, in which case people are profiles rather than plain contacts.</summary>
/// <param name="options">Kentico's Customer Data Platform options; off unless the host turned the platform on.</param>
internal sealed class CustomerDataPlatformDetector(IOptions<CustomerDataPlatformOptions> options)
{
    /// <summary>Gets whether Customer Data Platform is on; read on every access.</summary>
    public bool IsEnabled => options.Value.Enabled;
}

/// <summary>Names of Customer Data Platform object types and columns for SQL that reads profiles, so no other file touches its API.</summary>
internal static class CustomerDataPlatformNames
{
    /// <summary>The object type of a profile.</summary>
    public const string ProfileObjectType = ProfileInfo.OBJECT_TYPE;

    /// <summary>The primary key column of a profile.</summary>
    public const string ProfileIdColumn = nameof(ProfileInfo.ProfileID);

    /// <summary>The object type of the link between a profile and its contact.</summary>
    public const string ProfileReferenceObjectType = ProfileReferenceInfo.OBJECT_TYPE;

    /// <summary>The column of a profile reference that holds the profile's ID.</summary>
    public const string ProfileReferenceProfileIdColumn = nameof(ProfileReferenceInfo.ProfileReferenceProfileID);

    /// <summary>The column of a profile reference that holds the contact's ID.</summary>
    public const string ProfileReferenceContactIdColumn = nameof(ProfileReferenceInfo.ProfileReferenceContactID);
}

#pragma warning restore KXE0006
