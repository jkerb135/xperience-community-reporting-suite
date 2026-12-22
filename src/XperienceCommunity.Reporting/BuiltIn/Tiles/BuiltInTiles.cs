using CMS.Activities;
using CMS.ContentEngine.Internal;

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

    /// <summary>The heading of the tiles about orders.</summary>
    private const string Store = "Store";

    /// <summary>The heading of the tiles about emails.</summary>
    private const string Email = "Email";

    /// <summary>The heading of the tiles about registered people.</summary>
    private const string Members = "Members";

    /// <summary>The heading of the tiles about pages, reusable items and emails as editors see them.</summary>
    private const string Content = "Content";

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
        new("XperienceReporting.Orders", Store, "Orders", OrdersSource.Identifier)
        {
            Description = "Orders placed in this period. All statuses.",
            View = ReportView.Number("Orders", compare: true),
        },
        new("XperienceReporting.OrderValue", Store, "Order value", OrdersSource.Identifier)
        {
            Description = "What orders add up to, with tax and shipping. All statuses.",
            View = ReportView.Number("OrderValue", compare: true),
        },
        new("XperienceReporting.AverageOrderValue", Store, "Average order value", OrdersSource.Identifier)
        {
            Description = "The average order, with tax and shipping. All statuses.",
            View = ReportView.Number("AverageOrderValue", compare: true),
        },
        new("XperienceReporting.OrderValueOverTime", Store, "Order value over time", OrdersSource.Identifier)
        {
            Description = "What orders add up to, by day. All statuses.",
            View = ReportView.Line(["OrderValue"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.OrdersByStatus", Store, "Orders by status", OrdersSource.Identifier)
        {
            Description = "How far the orders of this period are.",
            View = ReportView.Bar("Status", "Orders"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.OrdersByCountry", Store, "Orders by country", OrdersSource.Identifier)
        {
            Description = "Orders by the country of the billing address. All statuses.",
            View = ReportView.Bar("Country", "Orders"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopProducts", Store, "Top products", ProductsSoldSource.Identifier)
        {
            Description = "The products ordered most. Sales without tax and shipping. All statuses.",
            View = ReportView.Table(["Product"], ["Units", "Sales"], topN: 50),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopCustomers", Store, "Top customers", OrdersSource.Identifier)
        {
            Description = "The customers who ordered for the most money. All statuses.",
            View = ReportView.Table(["Customer"], ["OrderValue", "Orders"], topN: 50),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.EmailsSent", Email, "Emails sent", EmailsSource.Identifier)
        {
            Description = "Messages sent from your email channels by day, one for each recipient.",
            View = ReportView.Line(["EmailsSent"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.OpenRate", Email, "Open rate", EmailsSource.Identifier)
        {
            Description = "Delivered emails of this period that were opened, now or later.",
            View = ReportView.Number("OpenRate", compare: true),
        },
        new("XperienceReporting.EmailResults", Email, "Email results", EmailsSource.Identifier)
        {
            Description = "What happened to the emails sent in this period.",
            View = ReportView.Table(["Email"], ["EmailsSent", "OpenRate", "ClickRate", "Unsubscribed"], topN: 50),
            Width = 8,
            Height = 5,
        },
        new("XperienceReporting.NewMembers", Members, "New members", MembersSource.Identifier)
        {
            Description = "People who registered in this period.",
            View = ReportView.Number("NewMembers", compare: true),
        },
        new("XperienceReporting.NewMembersOverTime", Members, "New members over time", MembersSource.Identifier)
        {
            Description = "People who registered, by day.",
            View = ReportView.Line(["NewMembers"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.ContentByStatus", Content, "Content by status", ContentItemsSource.Identifier)
        {
            Description = "Pages, reusable items and emails as they are now, whatever the date range.",
            View = ReportView.Bar("Status", "Items"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.RecentlyModifiedContent", Content, "Recently modified content", ContentItemsSource.Identifier)
        {
            Description = "The latest changes, whatever the date range.",
            View = ReportView.Rows(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataModifiedWhen), sortDescending: true, topN: 50),
            Width = 12,
            Height = 5,
        },
    ];
}
