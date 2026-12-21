#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.ContactManagement;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Globalization;
using CMS.OnlineForms;

using DancingGoat.Reporting.Docs;
using DancingGoat.Reporting.Examples;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

[assembly: RegisterReportDataSource<FormLeadsSource>(
    "DancingGoat.FormLeads",
    "Form leads",
    Description = "Form submissions by website channel. Example source in this site's code.",
    IconName = Icons.Chain,
    Permission = ReportingPermissions.MarketingData,
    Filters = [CountryFilter.Identifier],
    CacheMinutes = 5)]

namespace DancingGoat.Reporting.Examples;

/// <summary>
/// Form submissions logged as contact activities, for one form on chosen website channels, optionally only from contacts who submitted
/// it before. Its settings show the Kentico form controls a data source can use.
/// </summary>
/// <param name="activities">Builds the repeat submitters' subquery.</param>
/// <param name="forms">Finds the chosen form's workspace.</param>
public sealed class FormLeadsSource(IInfoProvider<ActivityInfo> activities, IInfoProvider<BizFormInfo> forms) : SqlReportDataSource<FormLeadsSettings>
{
    /// <summary>Declares the activities with their contact and country, the measures and the detail rows.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Activity a"
            + " INNER JOIN OM_Contact c ON c.ContactID = a.ActivityContactID"
            + " LEFT JOIN CMS_Country co ON co.CountryID = c.ContactCountryID")
        .TimeDimension("Submitted", "Submitted", $"a.{nameof(ActivityInfo.ActivityCreated)}")
        .Dimension("Country", "Country", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .Dimension("Page", "Page", $"a.{nameof(ActivityInfo.ActivityURL)}")
        .Measure("Submissions", "Submissions", "COUNT(*)", ReportFormat.Number)
        .Measure("Contacts", "Contacts", $"COUNT(DISTINCT a.{nameof(ActivityInfo.ActivityContactID)})", ReportFormat.Number, additive: false)
        .Rows();

    /// <summary>Names the chosen form's workspace, so only users who can view its forms get data. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the form is read synchronously.</param>
    /// <returns>The form's workspace; none when the form was deleted.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(FormLeadsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult(FormOptions.Find(forms, settings.Form).GetWorkspaces());

    /// <summary>Keeps the chosen form's submissions on the chosen channels, from repeat submitters when asked, in the selected country.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, FormLeadsSettings settings)
    {
        var formId = int.TryParse(settings.Form, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0;
        where.WhereEquals($"a.{nameof(ActivityInfo.ActivityType)}", PredefinedActivityType.BIZFORM_SUBMIT)
            .WhereEquals($"a.{nameof(ActivityInfo.ActivityItemID)}", formId)
            .WhereIn($"a.{nameof(ActivityInfo.ActivityChannelID)}", settings.WebsiteChannels.ToList());

        if (settings.OnlyRepeatSubmitters)
        {
            // Contacts with more earlier submissions of the form than the minimum; the subquery reads its own copy of the table.
            where.WhereIn($"a.{nameof(ActivityInfo.ActivityContactID)}", activities.Get()
                .Column(nameof(ActivityInfo.ActivityContactID))
                .WhereEquals(nameof(ActivityInfo.ActivityType), PredefinedActivityType.BIZFORM_SUBMIT)
                .WhereEquals(nameof(ActivityInfo.ActivityItemID), formId)
                .GroupBy(nameof(ActivityInfo.ActivityContactID))
                .Having($"COUNT(*) > {settings.MinimumEarlierSubmissions.ToString(CultureInfo.InvariantCulture)}"));
        }

        // The library has already checked that the value is one of the filter's options, so it is a country ID.
        if (query.Context.Filters.TryGetValue(CountryFilter.Identifier, out var country))
        {
            where.WhereEquals($"c.{nameof(ContactInfo.ContactCountryID)}", int.Parse(country, CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Gives the detail columns of the Rows view; the contact's email identifies a person.</summary>
    /// <param name="settings">The tile's settings; the columns don't depend on them.</param>
    /// <param name="cancellationToken">Not used: the columns are fixed.</param>
    /// <returns>The columns, each a column name of the tables in the source's table expression.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(FormLeadsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(ActivityInfo.ActivityCreated), "Submitted", ReportFormat.Text) { IsPersonalData = false },
            new(nameof(ActivityInfo.ActivityURL), "Page", ReportFormat.Text) { IsPersonalData = false },
            new(nameof(CountryInfo.CountryDisplayName), "Country", ReportFormat.Text) { IsPersonalData = false },
            new(nameof(ContactInfo.ContactEmail), "Contact email", ReportFormat.Text),
        ]);
}

/// <summary>The settings of a Form leads tile, drawn with Kentico's own form controls and checked by its rules.</summary>
public sealed class FormLeadsSettings : IReportSettings
{
    /// <summary>Gets or sets the ID of the form, from a drop-down filled by an options provider.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(FormOptions), Placeholder = "Choose a form", Order = 1)]
    [RequiredValidationRule(ErrorMessage = "Choose a form.")]
    public string? Form { get; set; }

    /// <summary>Gets or sets the IDs of the website channels whose submissions count.</summary>
    [ObjectIdSelectorComponent(ChannelInfo.OBJECT_TYPE, Label = "Website channel", WhereConditionProviderType = typeof(WebsiteChannels),
        Order = 2)]
    [RequiredValidationRule(ErrorMessage = "Select a website channel.")]
    public IEnumerable<int> WebsiteChannels { get; set; } = [];

    /// <summary>Gets or sets whether only contacts who submitted the form before count.</summary>
    [CheckBoxComponent(Label = "Only repeat submitters", Order = 3)]
    public bool OnlyRepeatSubmitters { get; set; }

    /// <summary>Gets or sets how many earlier submissions a repeat submitter has at least; shown only for repeat submitters.</summary>
    [NumberInputComponent(Label = "Minimum earlier submissions", Order = 4)]
    [VisibleIfTrue(nameof(OnlyRepeatSubmitters))]
    [MinimumIntegerValueValidationRule(2, ErrorMessage = "Enter a number from 2 to 20.")]
    [MaximumIntegerValueValidationRule(20, ErrorMessage = "Enter a number from 2 to 20.")]
    public int MinimumEarlierSubmissions { get; set; } = 2;
}
