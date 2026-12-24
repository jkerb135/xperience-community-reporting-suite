using CMS.Activities;
using CMS.ContentEngine.Internal;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The ready-made tiles over the data sources that come with the library.</summary>
internal static class BuiltInTiles
{
    /// <summary>The heading of the tiles about people.</summary>
    private const string Audience = "{$xperiencecommunity.reporting.tilegroups.audience$}";

    /// <summary>The heading of the tiles about what people do on the site.</summary>
    private const string Website = "{$xperiencecommunity.reporting.tilegroups.website$}";

    /// <summary>The heading of the tiles about submitted forms.</summary>
    private const string Forms = "{$xperiencecommunity.reporting.tilegroups.forms$}";

    /// <summary>The heading of the tiles about orders.</summary>
    private const string Store = "{$xperiencecommunity.reporting.tilegroups.store$}";

    /// <summary>The heading of the tiles about emails.</summary>
    private const string Email = "{$xperiencecommunity.reporting.tilegroups.email$}";

    /// <summary>The heading of the tiles about registered people.</summary>
    private const string Members = "{$xperiencecommunity.reporting.tilegroups.members$}";

    /// <summary>The heading of the tiles about pages, reusable items and emails as editors see them.</summary>
    private const string Content = "{$xperiencecommunity.reporting.tilegroups.content$}";

    /// <summary>The number of new people, compared with the period before.</summary>
    public static readonly ReadyMadeTile NewContacts = new("XperienceReporting.NewContacts", Audience, "{$xperiencecommunity.reporting.tiles.newcontacts.title$}", ContactsSource.Identifier)
    {
        CustomerDataPlatformTitle = "{$xperiencecommunity.reporting.tiles.newcontacts.profilestitle$}",
        Description = "{$xperiencecommunity.reporting.tiles.newcontacts.description$}",
        View = ReportView.Number("NewContacts", compare: true),
    };

    /// <summary>What people do, by day and type.</summary>
    public static readonly ReadyMadeTile ActivitiesByType = new("XperienceReporting.ActivitiesByType", Website, "{$xperiencecommunity.reporting.tiles.activitiesbytype.title$}", ActivitiesSource.Identifier)
    {
        Description = "{$xperiencecommunity.reporting.tiles.activitiesbytype.description$}",
        View = ReportView.Line("Activities", splitBy: "Type"),
        Width = 8,
        Height = 4,
    };

    /// <summary>The most visited pages.</summary>
    public static readonly ReadyMadeTile TopPages = new("XperienceReporting.TopPages", Website, "{$xperiencecommunity.reporting.tiles.toppages.title$}", ActivitiesSource.Identifier)
    {
        Description = "{$xperiencecommunity.reporting.tiles.toppages.description$}",
        View = ReportView.Table(["Page"], ["Activities", "Contacts"], topN: 50),
        Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
        Width = 6,
        Height = 5,
    };

    /// <summary>The submissions of each form.</summary>
    public static readonly ReadyMadeTile SubmissionsByForm = new("XperienceReporting.SubmissionsByForm", Forms, "{$xperiencecommunity.reporting.tiles.submissionsbyform.title$}", FormSubmissionsSource.Identifier)
    {
        Description = "{$xperiencecommunity.reporting.tiles.submissionsbyform.description$}",
        View = ReportView.Bar("Form", "Submissions"),
        Width = 6,
        Height = 5,
    };

    /// <summary>Gets every tile, in the order the dialog lists them.</summary>
    public static IReadOnlyList<ReadyMadeTile> All { get; } =
    [
        NewContacts,
        new("XperienceReporting.NewContactsOverTime", Audience, "{$xperiencecommunity.reporting.tiles.newcontactsovertime.title$}", ContactsSource.Identifier)
        {
            CustomerDataPlatformTitle = "{$xperiencecommunity.reporting.tiles.newcontactsovertime.profilestitle$}",
            Description = "{$xperiencecommunity.reporting.tiles.newcontactsovertime.description$}",
            View = ReportView.Line(["NewContacts"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.NewContactsByCountry", Audience, "{$xperiencecommunity.reporting.tiles.newcontactsbycountry.title$}", ContactsSource.Identifier)
        {
            CustomerDataPlatformTitle = "{$xperiencecommunity.reporting.tiles.newcontactsbycountry.profilestitle$}",
            Description = "{$xperiencecommunity.reporting.tiles.newcontactsbycountry.description$}",
            View = ReportView.Bar("Country", "NewContacts"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.PageVisits", Website, "{$xperiencecommunity.reporting.tiles.pagevisits.title$}", ActivitiesSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.pagevisits.description$}",
            View = ReportView.Line(["Activities"]),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.UniqueVisitors", Website, "{$xperiencecommunity.reporting.tiles.uniquevisitors.title$}", ActivitiesSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.uniquevisitors.description$}",
            View = ReportView.Number("Contacts", compare: true),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT },
        },
        TopPages,
        new("XperienceReporting.TopLandingPages", Website, "{$xperiencecommunity.reporting.tiles.toplandingpages.title$}", ActivitiesSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.toplandingpages.description$}",
            View = ReportView.Table(["Page"], ["Activities", "Contacts"], topN: 50),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.LANDING_PAGE },
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopReferringSites", Website, "{$xperiencecommunity.reporting.tiles.topreferringsites.title$}", ActivitiesSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.topreferringsites.description$}",
            View = ReportView.Bar("ReferringSite", "Activities"),
            Properties = new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT, LeaveOutOwnSites = true },
            Width = 6,
            Height = 5,
        },
        ActivitiesByType,
        new("XperienceReporting.FormSubmissionsOverTime", Forms, "{$xperiencecommunity.reporting.tiles.formsubmissionsovertime.title$}", FormSubmissionsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.formsubmissionsovertime.description$}",
            View = ReportView.Line(["Submissions"]),
            Width = 8,
            Height = 4,
        },
        SubmissionsByForm,
        new("XperienceReporting.Orders", Store, "{$xperiencecommunity.reporting.tiles.orders.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.orders.description$}",
            View = ReportView.Number("Orders", compare: true),
        },
        new("XperienceReporting.OrderValue", Store, "{$xperiencecommunity.reporting.tiles.ordervalue.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.ordervalue.description$}",
            View = ReportView.Number("OrderValue", compare: true),
        },
        new("XperienceReporting.AverageOrderValue", Store, "{$xperiencecommunity.reporting.tiles.averageordervalue.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.averageordervalue.description$}",
            View = ReportView.Number("AverageOrderValue", compare: true),
        },
        new("XperienceReporting.OrderValueOverTime", Store, "{$xperiencecommunity.reporting.tiles.ordervalueovertime.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.ordervalueovertime.description$}",
            View = ReportView.Line(["OrderValue"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.OrdersByStatus", Store, "{$xperiencecommunity.reporting.tiles.ordersbystatus.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.ordersbystatus.description$}",
            View = ReportView.Bar("Status", "Orders"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.OrdersByMonthAndStatus", Store, "{$xperiencecommunity.reporting.tiles.ordersbymonthandstatus.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.ordersbymonthandstatus.description$}",
            View = ReportView.Column("Created", "Orders", grain: ReportGrain.Month, splitBy: "Status", arrangement: ReportArrangement.Stacked),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.OrdersByCountry", Store, "{$xperiencecommunity.reporting.tiles.ordersbycountry.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.ordersbycountry.description$}",
            View = ReportView.Bar("Country", "Orders"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopProducts", Store, "{$xperiencecommunity.reporting.tiles.topproducts.title$}", ProductsSoldSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.topproducts.description$}",
            View = ReportView.Table(["Product"], ["Units", "Sales"], topN: 50),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.TopCustomers", Store, "{$xperiencecommunity.reporting.tiles.topcustomers.title$}", OrdersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.topcustomers.description$}",
            View = ReportView.Table(["Customer"], ["OrderValue", "Orders"], topN: 50),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.EmailsSent", Email, "{$xperiencecommunity.reporting.tiles.emailssent.title$}", EmailsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.emailssent.description$}",
            View = ReportView.Line(["EmailsSent"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.OpenRate", Email, "{$xperiencecommunity.reporting.tiles.openrate.title$}", EmailsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.openrate.description$}",
            View = ReportView.Number("OpenRate", compare: true),
        },
        new("XperienceReporting.EmailResults", Email, "{$xperiencecommunity.reporting.tiles.emailresults.title$}", EmailsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.emailresults.description$}",
            View = ReportView.Table(["Email"], ["EmailsSent", "OpenRate", "ClickRate", "Unsubscribed"], topN: 50),
            Width = 8,
            Height = 5,
        },
        new("XperienceReporting.NewMembers", Members, "{$xperiencecommunity.reporting.tiles.newmembers.title$}", MembersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.newmembers.description$}",
            View = ReportView.Number("NewMembers", compare: true),
        },
        new("XperienceReporting.NewMembersOverTime", Members, "{$xperiencecommunity.reporting.tiles.newmembersovertime.title$}", MembersSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.newmembersovertime.description$}",
            View = ReportView.Line(["NewMembers"]),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.ContentByStatus", Content, "{$xperiencecommunity.reporting.tiles.contentbystatus.title$}", ContentItemsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.contentbystatus.description$}",
            View = ReportView.Bar("Status", "Items"),
            Width = 6,
            Height = 5,
        },
        new("XperienceReporting.CreatedContentOverTime", Content, "{$xperiencecommunity.reporting.tiles.createdcontentovertime.title$}", ContentItemsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.createdcontentovertime.description$}",
            View = ReportView.Line(["Items"], ReportGrain.Week).ByDate("Created"),
            Width = 8,
            Height = 4,
        },
        new("XperienceReporting.RecentlyCreatedContent", Content, "{$xperiencecommunity.reporting.tiles.recentlycreatedcontent.title$}", ContentItemsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.recentlycreatedcontent.description$}",
            View = ReportView.Rows(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataCreatedWhen), sortDescending: true, topN: 50),
            Width = 12,
            Height = 5,
        },
        new("XperienceReporting.RecentlyModifiedContent", Content, "{$xperiencecommunity.reporting.tiles.recentlymodifiedcontent.title$}", ContentItemsSource.Identifier)
        {
            Description = "{$xperiencecommunity.reporting.tiles.recentlymodifiedcontent.description$}",
            View = ReportView.Rows(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataModifiedWhen), sortDescending: true, topN: 50),
            Width = 12,
            Height = 5,
        },
    ];
}
