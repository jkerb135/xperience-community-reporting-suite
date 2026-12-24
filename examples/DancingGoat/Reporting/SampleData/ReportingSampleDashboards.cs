#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.DataEngine;
using CMS.OnlineForms;
using CMS.Websites;

using DancingGoat.Helpers.Generator;
using DancingGoat.Reporting.Examples;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.SampleData;

/// <summary>
/// Creates the sample dashboards over the reporting sample data: a marketing overview, store performance, form submission detail, emails and
/// members, and a dashboard of tiles that show no data. A dashboard whose code name already exists is left as it is.
/// </summary>
/// <param name="provisioner">Creates the dashboards.</param>
/// <param name="forms">Reads Form Builder forms, whose IDs the Form leads tiles store.</param>
public sealed class ReportingSampleDashboards(DashboardProvisioner provisioner, IInfoProvider<BizFormInfo> forms)
{
    /// <summary>The Dancing Goat Contact Us form.</summary>
    private const string CONTACT_US_FORM_NAME = "DancingGoatContactUs";

    /// <summary>The Form leads data source.</summary>
    private const string FORM_LEADS = "DancingGoat.FormLeads";

    /// <summary>The Orders data source.</summary>
    private const string ORDERS = "DancingGoat.Orders";

    /// <summary>The library's Emails data source.</summary>
    private const string EMAILS = "XperienceReporting.Emails";

    /// <summary>The library's Members data source.</summary>
    private const string MEMBERS = "XperienceReporting.Members";

    /// <summary>Creates each sample dashboard with its tiles unless its code name exists. Writes to the database.</summary>
    /// <param name="websiteChannelId">The channel ID of the Dancing Goat website channel, whose form submissions the Form leads tiles count.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    public async Task<string> Create(int websiteChannelId, CancellationToken cancellationToken)
    {
        // The Form drop-downs of the tiles store the form's ID as text.
        var formIds = (await forms.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(form => form.FormName, form => form.FormID.ToString(CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);
        int created = 0;

        foreach (var dashboard in Definitions(formIds, websiteChannelId))
        {
            if ((await provisioner.Ensure(dashboard, cancellationToken)).Created)
            {
                created++;
            }
        }

        return created == 0 ? "Sample dashboards: already created." : $"Created {created} sample dashboards.";
    }

    /// <summary>Gives the sample dashboards.</summary>
    /// <param name="formIds">The forms' IDs as text, by code name; a missing form leaves its tiles asking to be configured.</param>
    /// <param name="websiteChannelId">The channel ID of the Dancing Goat website channel.</param>
    /// <returns>The dashboards.</returns>
    private static DashboardDefinition[] Definitions(IReadOnlyDictionary<string, string> formIds, int websiteChannelId)
    {
        string? coffee = formIds.GetValueOrDefault(DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_FORM_NAME);
        string? contactUs = formIds.GetValueOrDefault(CONTACT_US_FORM_NAME);
        string? subscription = formIds.GetValueOrDefault(DigitalMarketingGeneratorConstants.NEWSLETTER_SUBSCRIPTION_FORM_NAME);

        FormLeadsSettings Leads(string? form) => new() { Form = form, WebsiteChannels = [websiteChannelId] };
        FormLeadsSettings RepeatLeads(string? form, int minimum) => new()
        {
            Form = form,
            WebsiteChannels = [websiteChannelId],
            OnlyRepeatSubmitters = true,
            MinimumEarlierSubmissions = minimum,
        };

        return
        [
            new("DancingGoat.SampleMarketingOverview", "Marketing overview",
            [
                new(FORM_LEADS, "Form submissions", 0, 0, 4, 3) { View = ReportView.Number("Submissions", compare: true), Properties = Leads(coffee) },
                new(FORM_LEADS, "Unique submitters", 4, 0, 4, 3) { View = ReportView.Number("Contacts", compare: true), Properties = Leads(coffee) },
                new("DancingGoat.ActivePeople", "Active contacts", 8, 0, 4, 3) { Description = "This tile counts the contacts who did anything we track, such as visiting a page, sending a form or clicking a link." },
                new(FORM_LEADS, "Submissions over time", 0, 3, 6, 4) { View = ReportView.Line(["Submissions"]), Properties = Leads(contactUs) },
                new(FORM_LEADS, "Submissions by country", 6, 3, 6, 4)
                {
                    View = ReportView.Donut("Country", "Submissions", topN: 5, other: true),
                    Properties = Leads(contactUs),
                },
                new("DancingGoat.CoffeeSamplerFunnel", "Coffee sampler funnel", 0, 7, 6, 4)
                {
                    Properties = new CoffeeSamplerFunnelProperties
                    {
                        SamplerPage = [new WebPageRelatedItem { WebPageGuid = Guid.Parse(DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_PAGE_GUID) }],
                        Form = coffee,
                    },
                },
                new(FORM_LEADS, "Repeat submitters", 6, 7, 6, 4)
                {
                    Description = "This tile counts the contacts who have sent the coffee sample form at least 3 times in total.",
                    View = ReportView.Table(["Country"], ["Submissions", "Contacts"], sortBy: "Submissions"),
                    Properties = RepeatLeads(coffee, 2),
                },
            ]),
            new("DancingGoat.SampleStorePerformance", "Store performance",
            [
                new(ORDERS, "Revenue", 0, 0, 4, 3) { View = ReportView.Number("Revenue", compare: true) },
                new(ORDERS, "Average order", 4, 0, 4, 3) { View = ReportView.Number("AverageOrder", compare: true) },
                new(ORDERS, "Orders", 8, 0, 4, 3) { View = ReportView.Number("Orders", compare: true) },
                new(ORDERS, "Revenue by week", 0, 3, 6, 4) { View = ReportView.Line(["Revenue"], ReportGrain.Week) },
                new(ORDERS, "Orders by status", 6, 3, 6, 4) { View = ReportView.Line("Orders", splitBy: "Status", ReportGrain.Week) },
                new(ORDERS, "Payment methods", 0, 7, 6, 4) { View = ReportView.Bar("PaymentMethod", "Orders") },
                new(ORDERS, "Shipping methods", 6, 7, 6, 4) { View = ReportView.Donut("ShippingMethod", "Revenue") },
                new("DancingGoat.NewCustomers", "New customers", 0, 11, 6, 4)
                {
                    View = ReportView.Line("Customers", splitBy: "HasAccount", ReportGrain.Week),
                },
                new("DancingGoat.CartsAndOrders", "Carts and orders", 6, 11, 6, 4)
                {
                    Description = "This tile counts the carts changed in this period, including ones that became orders. It isn't a count of abandoned carts.",
                },
                new(ORDERS, "Status summary", 0, 15, 12, 4) { View = ReportView.Table(["Status"], ["Orders", "Revenue", "AverageOrder"]) },
            ])
            {
                DefaultRangeDays = 90,
            },
            new("DancingGoat.SampleFormSubmissions", "Form submissions detail",
            [
                new(FORM_LEADS, "Latest Contact Us submissions", 0, 0, 12, 5)
                {
                    View = ReportView.Rows(sortBy: nameof(ActivityInfo.ActivityCreated)),
                    Properties = Leads(contactUs),
                },
                new(FORM_LEADS, "Submissions by country", 0, 5, 6, 4) { View = ReportView.Bar("Country", "Submissions"), Properties = Leads(subscription) },
                new(FORM_LEADS, "Monthly submissions", 6, 5, 6, 4)
                {
                    View = ReportView.Line(["Submissions", "Contacts"], ReportGrain.Month),
                    Properties = Leads(subscription),
                },
            ])
            {
                DefaultRangeDays = 90,
            },
            new("DancingGoat.SampleEmailsAndMembers", "Emails and members",
            [
                new(EMAILS, "Open rate", 0, 0, 4, 3) { View = ReportView.Number("OpenRate", compare: true) },
                new(EMAILS, "Click rate", 4, 0, 4, 3) { View = ReportView.Number("ClickRate", compare: true) },
                new(MEMBERS, "New members", 8, 0, 4, 3) { View = ReportView.Number("NewMembers", compare: true) },
                new(EMAILS, "Emails sent by purpose", 0, 3, 6, 4) { View = ReportView.Bar("Purpose", "EmailsSent") },
                new(MEMBERS, "New members by sign-in", 6, 3, 6, 4) { View = ReportView.Line("NewMembers", splitBy: "SignIn", ReportGrain.Week) },
                new(EMAILS, "Email results", 0, 7, 12, 4)
                {
                    View = ReportView.Table(["Email"], ["EmailsSent", "Bounced", "OpenRate", "ClickRate", "Unsubscribed"], sortBy: "EmailsSent"),
                },
            ])
            {
                DefaultRangeDays = 90,
            },
            new("DancingGoat.SampleTileStates", "Tile states",
            [
                // Waits past the tile timeout: the error message with Try again.
                new("DancingGoat.SlowSample", "Slow sample", 0, 0, 4, 3),

                // No view: asks to be configured.
                new(ORDERS, "Orders, no view yet", 4, 0, 4, 3),

                // Dancing Goat logs no custom activity types: the no-data message. Not available while Customer Data Platform is on.
                new("DancingGoat.CustomActivities", "Custom activities", 8, 0, 4, 3) { View = ReportView.Line(["Activities"]) },

                // Few contacts submitted a form more than 6 times: an empty or nearly empty table.
                new(FORM_LEADS, "Repeat submitters, minimum 6", 0, 3, 6, 4)
                {
                    Description = "This tile counts the contacts who have sent the coffee sample form at least 7 times in total.",
                    View = ReportView.Table(["Country"], ["Submissions", "Contacts"]),
                    Properties = RepeatLeads(coffee, 6),
                },
            ]),
        ];
    }
}
