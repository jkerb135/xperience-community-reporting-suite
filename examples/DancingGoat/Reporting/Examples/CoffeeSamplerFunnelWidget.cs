#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;
using CMS.OnlineForms;
using CMS.Websites;

using DancingGoat.Reporting.Docs;
using DancingGoat.Reporting.Examples;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;
using Kentico.Xperience.Admin.Websites.FormAnnotations;

using XperienceCommunity.Reporting;

[assembly: RegisterReportWidget<CoffeeSamplerFunnelWidget>(
    "DancingGoat.CoffeeSamplerFunnel",
    "Coffee sampler funnel",
    Description = "This tile shows the sampler page views, the form starts and the requests sent.",
    IconName = Icons.Funnel,
    Permission = SamplerPermission.Name,
    Filters = [ReportingFilters.Country],
    CacheMinutes = 5)]

namespace DancingGoat.Reporting.Examples;

/// <summary>
/// A custom widget: how many contacts viewed the coffee sampler page, and how many of them then submitted the sampler request form,
/// as a funnel or, with conversion rates, as a table.
/// </summary>
/// <param name="activities">Counts the contacts' activities.</param>
/// <param name="forms">Finds the chosen form's workspace.</param>
/// <param name="contacts">Reads the contacts behind a step.</param>
[RecordsPermission(ContactManagementApplication.IDENTIFIER)]
public sealed class CoffeeSamplerFunnelWidget(IInfoProvider<ActivityInfo> activities, IInfoProvider<BizFormInfo> forms, IInfoProvider<ContactInfo> contacts)
    : ReportWidget<CoffeeSamplerFunnelProperties>
{
    /// <summary>The records key of the first step.</summary>
    private const string Views = "views";

    /// <summary>The records key of the second step.</summary>
    private const string Requests = "requests";

    /// <summary>Names the chosen form's workspace, so only users who can view its forms get data. Reads the database.</summary>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Not used: the form is read synchronously.</param>
    /// <returns>The form's workspace; none when no form is chosen or the form was deleted.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CoffeeSamplerFunnelProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult(FormOptions.Find(forms, properties.Form).GetWorkspaces());

    /// <summary>Counts the funnel's steps in the range and the selected country. Reads the database.</summary>
    /// <param name="context">The range and filter values.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The steps as a funnel, or as a table with conversion rates.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CoffeeSamplerFunnelProperties properties, CancellationToken cancellationToken)
    {
        if (Steps(context, properties) is not var (viewers, requesters))
        {
            return ReportResult.Empty("Choose the sampler page and form in the tile's properties.");
        }

        int views = await Count(viewers, cancellationToken);
        int requests = await Count(requesters, cancellationToken);

        if (!properties.ShowConversionRates)
        {
            return new BreakdownResult([new("Viewed the sampler page", views) { RecordsKey = Views }, new("Sent a sampler request", requests) { RecordsKey = Requests }], ReportFormat.Number, BreakdownDisplay.Funnel);
        }

        return new TableResult(
            [new("Step", ReportFormat.Text), new("Contacts", ReportFormat.Number), new("Conversion", ReportFormat.Percent)],
            [
                ["Viewed the sampler page", views, 1m],
                ["Sent a sampler request", requests, views == 0 ? 0m : Math.Round((decimal)requests / views, 4)],
            ]);
    }

    /// <summary>Lists the contacts of a step. Reads the database.</summary>
    /// <param name="context">The range and filter values.</param>
    /// <param name="recordsKey">The step's key.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The contacts, the newest first.</returns>
    /// <exception cref="ArgumentException">When the tile has no such step.</exception>
    public override Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CoffeeSamplerFunnelProperties properties, CancellationToken cancellationToken) =>
        (recordsKey, Steps(context, properties)) switch
        {
            (Views, var (viewers, _)) => contacts.ToRecords(viewers, cancellationToken),
            (Requests, var (_, requesters)) => contacts.ToRecords(requesters, cancellationToken),
            _ => throw new ArgumentException("The funnel has no such step.", nameof(recordsKey)),
        };

    /// <summary>Builds the queries of the two steps.</summary>
    /// <param name="context">The range and filter values.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <returns>The IDs of the contacts who viewed the page, and of those of them who submitted the form; null when the page or form isn't chosen.</returns>
    private (ObjectQuery<ActivityInfo> Viewers, ObjectQuery<ActivityInfo> Requesters)? Steps(ReportContext context, CoffeeSamplerFunnelProperties properties)
    {
        if (properties.SamplerPage.FirstOrDefault()?.WebPageGuid is not { } pageGuid
            || !int.TryParse(properties.Form, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int formId))
        {
            return null;
        }

        var viewers = Contacts(context, PredefinedActivityType.PAGE_VISIT, new WhereCondition().WhereEquals(nameof(ActivityInfo.ActivityWebPageItemGUID), pageGuid));
        return (viewers, Contacts(context, PredefinedActivityType.BIZFORM_SUBMIT, new WhereCondition().WhereEquals(nameof(ActivityInfo.ActivityItemID), formId))
            .WhereIn(nameof(ActivityInfo.ActivityContactID), viewers));
    }

    /// <summary>Builds the query of contacts with an activity of a type on one item in the range and the selected countries.</summary>
    /// <param name="context">The range and filter values.</param>
    /// <param name="activityType">The activity type.</param>
    /// <param name="item">The condition that picks the item: the page or the form.</param>
    /// <returns>The query of distinct contact IDs.</returns>
    private ObjectQuery<ActivityInfo> Contacts(ReportContext context, string activityType, WhereCondition item)
    {
        var query = activities.Get()
            .Column(nameof(ActivityInfo.ActivityContactID))
            .Distinct()
            .WhereEquals(nameof(ActivityInfo.ActivityType), activityType)
            .Where(item)
            .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(ActivityInfo.ActivityCreated), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));

        // The library has already checked that each value is one of the filter's options, so it is a country's code name.
        if (context.Filters.TryGetValue(ReportingFilters.Country, out var countries))
        {
            query.WhereIn(nameof(ActivityInfo.ActivityContactID), new ObjectQuery<ContactInfo>()
                .Column(nameof(ContactInfo.ContactID))
                .WhereIn(nameof(ContactInfo.ContactCountryID), new ObjectQuery<CountryInfo>()
                    .Column(nameof(CountryInfo.CountryID))
                    .WhereIn(nameof(CountryInfo.CountryName), countries.ToList())));
        }

        return query;
    }

    /// <summary>Counts the rows of a query. Reads the database.</summary>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The count.</returns>
    private static async Task<int> Count(ObjectQuery<ActivityInfo> query, CancellationToken cancellationToken) =>
        (await query.GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).Count();
}

/// <summary>The properties of a Coffee sampler funnel tile.</summary>
public sealed class CoffeeSamplerFunnelProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets the sampler page.</summary>
    [WebPageSelectorComponent(Label = "Sampler page", MaximumPages = 1, Order = 1)]
    [RequiredValidationRule(ErrorMessage = "Select the sampler page.")]
    public IEnumerable<WebPageRelatedItem> SamplerPage { get; set; } = [];

    /// <summary>Gets or sets the ID of the sampler request form.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(FormOptions), Placeholder = "Choose a form", Order = 2)]
    [RequiredValidationRule(ErrorMessage = "Choose a form.")]
    public string? Form { get; set; }

    /// <summary>Gets or sets whether the tile shows a table with conversion rates instead of the funnel.</summary>
    [CheckBoxComponent(Label = "Show conversion rates", Order = 3)]
    public bool ShowConversionRates { get; set; }
}
