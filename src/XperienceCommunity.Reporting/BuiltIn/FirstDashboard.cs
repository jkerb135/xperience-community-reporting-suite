namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The dashboard a new installation starts with, over the data sources that come with the library.</summary>
internal static class FirstDashboard
{
    /// <summary>Defines the dashboard: new contacts, activities by type, submissions by form and the most visited pages.</summary>
    /// <param name="customerDataPlatform">Whether the site's people are profiles instead of contacts.</param>
    /// <returns>The dashboard.</returns>
    public static DashboardDefinition Define(bool customerDataPlatform) => new("XperienceReporting.MarketingOverview", "Marketing overview",
    [
        new(ContactsSource.Identifier, customerDataPlatform ? "New profiles" : "New contacts", 0, 0, 4, 4) { View = ReportView.Number("NewContacts", compare: true) },
        new(ActivitiesSource.Identifier, "Activities by type", 4, 0, 8, 4) { View = ReportView.Line("Activities", splitBy: "Type") },
        new(FormSubmissionsSource.Identifier, "Submissions by form", 0, 4, 6, 5) { View = ReportView.Bar("Form", "Submissions") },
        new(ActivitiesSource.Identifier, "Top pages", 6, 4, 6, 5)
        {
            View = ReportView.Table(["Page"], ["Activities", "Contacts"], topN: 50),
            Properties = new ActivitiesSettings { ActivityType = CMS.Activities.PredefinedActivityType.PAGE_VISIT },
        },
    ]);
}
