using System.Runtime.CompilerServices;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Starts Kentico's services before the first test, because every text the library shows comes from its resource files.</summary>
internal static class StartKentico
{
    /// <summary>Starts the services; no database connection is opened.</summary>
    [ModuleInitializer]
    public static void Start()
    {
        // A site registers the library before Kentico's services exist, so this is the only moment a test can do the same.
        BeforeStart = Record.Exception(() => new ReportRegistry([typeof(ReportingPermissions).Assembly, typeof(ProbeWidget).Assembly]));
        _ = KenticoForms.Provider;
    }

    /// <summary>Gets why the registrations couldn't be read before Kentico started; null when they could.</summary>
    public static Exception? BeforeStart { get; private set; }
}
