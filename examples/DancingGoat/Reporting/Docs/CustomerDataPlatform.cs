#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.ContactManagement;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;
using DancingGoat.Reporting.Examples;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;

// docs:start active-people-registration
[assembly: RegisterReportWidget<ActivePeopleWidget>(
    "DancingGoat.ActivePeople",
    "Active contacts",
    CustomerDataPlatformDisplayName = "Active profiles",
    Description = "This tile counts the people with at least one activity in the range, and compares them with the previous period.",
    IconName = Icons.Users)]
// docs:end active-people-registration

// docs:start custom-activities-registration
[assembly: RegisterReportDataSource<CustomActivitiesSource>(
    "DancingGoat.CustomActivities",
    "Custom activities",
    Description = "This data source reports the activities of the site's custom activity types.",
    IconName = Icons.LogActivity,
    Availability = ReportAvailability.WithoutCustomerDataPlatform,
    AllowAssistant = true)]
// docs:end custom-activities-registration

namespace DancingGoat.Reporting.Docs;

// docs:start active-people-widget
/// <summary>
/// Counts the people with at least one activity in the range: distinct contacts, or distinct profiles while Customer Data Platform is on.
/// </summary>
/// <param name="activities">Finds the contacts behind the count.</param>
/// <param name="contacts">Reads those contacts.</param>
[RecordsPermission(ContactManagementApplication.IDENTIFIER, Availability = ReportAvailability.WithoutCustomerDataPlatform)]
public sealed class ActivePeopleWidget(IInfoProvider<ActivityInfo> activities, IInfoProvider<ContactInfo> contacts) : ReportWidget
{
    /// <summary>Counts the people active in the range and in the previous period. Reads the database twice.</summary>
    /// <param name="context">The selected range, its previous period, and whether Customer Data Platform is on.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The count for the range, compared with the previous period.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        int current = await CountPeople(context.CustomerDataPlatform, context.From, context.To, cancellationToken);
        int previous = await CountPeople(context.CustomerDataPlatform, context.PreviousFrom, context.PreviousTo, cancellationToken);
        return new KpiResult(current, previous, ReportFormat.Number) { RecordsKey = "contacts" };
    }

    /// <summary>Lists the contacts active in the range. Never called while Customer Data Platform is on, because the attribute doesn't count then.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="recordsKey">Not used: the widget shows one number.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The contacts, the newest first.</returns>
    public override Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CancellationToken cancellationToken) =>
        contacts.ToRecords(
            activities.Get()
                .Column(nameof(ActivityInfo.ActivityContactID))
                .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), context.From.ToDateTime(TimeOnly.MinValue))
                .WhereLessThan(nameof(ActivityInfo.ActivityCreated), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue)),
            cancellationToken);

    /// <summary>Counts the people with an activity between two days, both included. Reads the database.</summary>
    /// <param name="customerDataPlatform">Whether to count profiles instead of contacts.</param>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The number of distinct contacts or profiles.</returns>
    private static async Task<int> CountPeople(bool customerDataPlatform, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        // Activities still point at contacts. With Customer Data Platform, each contact belongs to a profile through a profile reference,
        // and contacts from before it was turned on have none, so they don't count.
        string people = customerDataPlatform
            ? $"SELECT COUNT(DISTINCT r.{nameof(ProfileReferenceInfo.ProfileReferenceProfileID)}) FROM OM_Activity a"
                + $" INNER JOIN OM_ProfileReference r ON r.{nameof(ProfileReferenceInfo.ProfileReferenceContactID)} = a.{nameof(ActivityInfo.ActivityContactID)}"
            : $"SELECT COUNT(DISTINCT a.{nameof(ActivityInfo.ActivityContactID)}) FROM OM_Activity a";

        // The dates are parameters, never part of the query text.
        var parameters = new QueryDataParameters
        {
            { "@From", from.ToDateTime(TimeOnly.MinValue) },
            { "@To", to.AddDays(1).ToDateTime(TimeOnly.MinValue) },
        };
        object count = await ConnectionHelper.ExecuteScalarAsync(
            $"{people} WHERE a.{nameof(ActivityInfo.ActivityCreated)} >= @From AND a.{nameof(ActivityInfo.ActivityCreated)} < @To",
            parameters,
            QueryTypeEnum.SQLQuery,
            cancellationToken);
        return Convert.ToInt32(count, System.Globalization.CultureInfo.InvariantCulture);
    }
}
// docs:end active-people-widget

// docs:start custom-activities-source
/// <summary>Activities of custom activity types, which Kentico doesn't record while Customer Data Platform is on.</summary>
public sealed class CustomActivitiesSource : SqlReportDataSource
{
    /// <summary>Declares the activity date, the activity type and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<ActivityInfo>("a")
        .Join<ActivityInfo, ActivityTypeInfo>("t", a => a.ActivityType, t => t.ActivityTypeName)
        .TimeDimension<ActivityInfo>("Logged", "Logged", a => a.ActivityCreated)
        .Dimension<ActivityTypeInfo>("Type", "Activity type", t => t.ActivityTypeDisplayName)
        .Count("Activities", "Activities");

    /// <summary>Keeps only activities of custom types.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query; not used.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    public override void Where(WhereCondition where, ReportQuery query, NoReportSettings settings) =>
        where.WhereTrue($"t.{nameof(ActivityTypeInfo.ActivityTypeIsCustom)}");
}
// docs:end custom-activities-source
