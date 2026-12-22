using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Starts what Kentico needs to write the text of a query.</summary>
internal static class KenticoText
{
    private static readonly Lazy<bool> started = new(() =>
    {
        // Kentico starts once per test run, and its forms need a service registered before that.
        _ = KenticoForms.Provider;

        // Typed sources read table names from Kentico's classes, which live in the database.
        new ContactInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(ContactInfo.OBJECT_TYPE, string.Empty, "OM_Contact");
        new CountryInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(CountryInfo.OBJECT_TYPE, string.Empty, "CMS_Country");
        return true;
    });

    /// <summary>Starts Kentico's services once; no database connection is opened.</summary>
    public static void Start() => _ = started.Value;
}
