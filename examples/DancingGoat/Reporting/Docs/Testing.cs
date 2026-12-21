#nullable enable

using System;

using Microsoft.Extensions.DependencyInjection;

namespace DancingGoat.Reporting.Docs;

// docs:start registrations-check
/// <summary>Checks the site's report registrations without starting the site.</summary>
public static class ReportRegistrationsCheck
{
    /// <summary>
    /// Reads every data source, widget and filter registration of the discoverable assemblies and runs each data source's
    /// <c>Describe</c>, exactly as the site does at startup. Needs no database.
    /// </summary>
    /// <exception cref="InvalidOperationException">When a registration or description is invalid; the message lists every problem.</exception>
    public static void Run() => new ServiceCollection().AddXperienceReporting();
}
// docs:end registrations-check
