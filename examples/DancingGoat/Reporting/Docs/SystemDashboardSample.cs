#nullable enable

using Microsoft.Extensions.Configuration;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

// The class isn't registered, so the example site doesn't create the dashboard.
// docs:start system-dashboard
/// <summary>Defines the overview dashboard that comes with Acme's code.</summary>
/// <param name="configuration">The site's configuration, which sets the default range.</param>
public sealed class AcmeOverview(IConfiguration configuration) : SystemDashboard
{
    /// <summary>Defines the dashboard: new contacts and the form submissions of each form.</summary>
    /// <returns>The dashboard, with the code name the class is registered under.</returns>
    public override DashboardDefinition Define() =>
        new("Acme.Overview", "Acme overview",
        [
            new("XperienceReporting.Contacts", "New contacts", 0, 0, 4, 4) { View = ReportView.Number("NewContacts", compare: true) },
            new("XperienceReporting.FormSubmissions", "Submissions by form", 4, 0, 8, 4) { View = ReportView.Bar("Form", "Submissions") },
        ])
        {
            // 7, 30 or 90 days.
            DefaultRangeDays = configuration.GetValue("Acme:DefaultRangeDays", 90),
            Filters = [ReportingFilters.Country, ReportingFilters.Form],
            IsRestricted = true,
        };
}
// docs:end system-dashboard
