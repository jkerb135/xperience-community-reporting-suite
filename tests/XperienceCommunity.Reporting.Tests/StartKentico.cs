using System.Runtime.CompilerServices;

using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;
using CMS.Membership;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>
/// Starts Kentico's services before the first test, because every text the library shows comes from its resource files, and gives the table
/// names that queries are written with.
/// </summary>
internal static class StartKentico
{
    /// <summary>Starts the services; no database connection is opened.</summary>
    [ModuleInitializer]
    public static void Start()
    {
        // A site registers the library before Kentico's services exist, so this is the only moment a test can do the same.
        BeforeStart = Record.Exception(() => new ReportRegistry([typeof(ReportingPermissions).Assembly, typeof(ProbeWidget).Assembly]));
        _ = KenticoForms.Provider;

        // Typed sources read table names from Kentico's classes, which live in the database.
        new ContactInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(ContactInfo.OBJECT_TYPE, string.Empty, "OM_Contact");
        new CountryInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(CountryInfo.OBJECT_TYPE, string.Empty, "CMS_Country");
        new StateInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(StateInfo.OBJECT_TYPE, string.Empty, "CMS_State");
        new MemberInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(MemberInfo.OBJECT_TYPE, string.Empty, "CMS_Member");
    }

    /// <summary>Gets why the registrations couldn't be read before Kentico started; null when they could.</summary>
    public static Exception? BeforeStart { get; private set; }
}
