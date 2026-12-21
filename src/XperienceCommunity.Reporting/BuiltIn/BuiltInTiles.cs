using CMS.Activities;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The ready-made tiles over the data sources that come with the library.</summary>
internal static class BuiltInTiles
{
    /// <summary>The heading of the tiles about people.</summary>
    private const string Audience = "Audience";

    /// <summary>The heading of the tiles about what people do on the site.</summary>
    private const string Website = "Website";

    /// <summary>The heading of the tiles about submitted forms.</summary>
    private const string Forms = "Forms";

    /// <summary>The number of new people, compared with the period before.</summary>
    public static readonly ReadyMadeTile NewContacts = new("XperienceReporting.NewContacts", Audience, "New contacts", ContactsSource.Identifier)
    {
        CustomerDataPlatformTitle = "New profiles",
        Description = "People first seen in this period.",
        View = ReportView.Number("NewContacts", compare: true),
    };

    /// <summary>What people do, by day and type.</summary>
    public static readonly ReadyMadeTile ActivitiesByType = new("XperienceReporting.ActivitiesByType", Website, "Activities by type", ActivitiesSource.Identifier)
    {
        Description = "What people do on your site, by day.",
        View = ReportView.Line("Activities", splitBy: "Type"),
        Width = 8,
        Height = 4,
    };

    /// <summary>The most visited pages.</summary>
    public static readonly ReadyMadeTile TopPages = new("XperienceReporting.TopPages", Website, "Top pages", ActivitiesSource.Identifier)
    {
        Description = "The most viewed pages. Tracked visitors only.",
        View = ReportView.Table(["Page"], ["Activities", "Contacts"], topN: 50),
        Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
        Width = 6,
        Height = 5,
    };

    /// <summary>The submissions of each form.</summary>
    public static readonly ReadyMadeTile SubmissionsByForm = new("XperienceReporting.SubmissionsByForm", Forms, "Submissions by form", FormSubmissionsSource.Identifier)
    {
        Description = "How often each form was submitted.",
        View = ReportView.Bar("Form", "Submissions"),
        Width = 6,
        Height = 5,
    };

    /// <summary>Gets every tile, in the order the dialog lists them.</summary>
    public static IReadOnlyList<ReadyMadeTile> All { get; } =
    [
        NewContacts,
        new("XperienceReporting.NewContactsOverTime", Audience, "New contacts over time", ContactsSource.Identifier)
        {
            CustomerDataPlatformTitle = "New profiles over time",
            Description = "People first seen, by day.",
            View = ReportView.Line(["NewContacts"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.NewContactsByCountry", Audience, "New contacts by country", ContactsSource.Identifier)
        {
            CustomerDataPlatformTitle = "New profiles by country",
            Description = "People first seen in this period, by their country.",
            View = ReportView.Bar("Country", "NewContacts"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.PageVisits", Website, "Page visits", ActivitiesSource.Identifier)
        {
            Description = "Page views by day. Tracked visitors only.",
            View = ReportView.Line(["Activities"]),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.UniqueVisitors", Website, "Unique visitors", ActivitiesSource.Identifier)
        {
            Description = "People who viewed a page. Tracked visitors only.",
            View = ReportView.Number("Contacts", compare: true),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
        },
        TopPages,
        new("XperienceReporting.TopLandingPages", Website, "Top landing pages", ActivitiesSource.Identifier)
        {
            Description = "The pages where visits start. Tracked visitors only.",
            View = ReportView.Table(["Page"], ["Activities", "Contacts"], topN: 50),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.LANDING_PAGE },
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopReferringSites", Website, "Top referring sites", ActivitiesSource.Identifier)
        {
            Description = "The sites people came from. Tracked visitors only.",
            View = ReportView.Bar("ReferringSite", "Activities"),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT, LeaveOutOwnSites = true },
            Width = 6,
            Height = 5,
        },
        ActivitiesByType,
        new("XperienceReporting.FormSubmissionsOverTime", Forms, "Form submissions", FormSubmissionsSource.Identifier)
        {
            Description = "Submitted forms, by day.",
            View = ReportView.Line(["Submissions"]),
            Width = 8,
            Height = 4,
        },
        SubmissionsByForm,
    ];
}
