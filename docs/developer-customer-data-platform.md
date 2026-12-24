---
title: Customer Data Platform in code
parent: Developers
nav_order: 90
---

# Customer Data Platform in code

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Support sites with and without Kentico's Customer Data Platform from the same code. The library reads Kentico's own setting, so there's nothing to configure: name your component for each mode, branch your queries on `ReportContext.CustomerDataPlatform`, and mark what works in only one mode.

## How the mode is read

The library reads Kentico's `CustomerDataPlatformOptions.Enabled` on every tile load and every **Add tile** dialog. The site turns Customer Data Platform on with Kentico's own configuration; the library has no option for it.

Turning Customer Data Platform on changes the data that your queries read:

- People are **profiles**, and each profile is linked to its contacts through the `OM_ProfileReference` table.
- Activities still point at contacts, so a query that counts profiles has to join that table.
- Contacts from before Customer Data Platform was turned on have no profile.
- Xperience doesn't record some data in this mode, such as custom activities and email marketing.

## Name it for each mode

<!-- sample: CustomerDataPlatform.cs#active-people-registration -->
```csharp
[assembly: RegisterReportWidget<ActivePeopleWidget>(
    "DancingGoat.ActivePeople",
    "Active contacts",
    CustomerDataPlatformDisplayName = "Active profiles",
    Description = "This tile counts the people with at least one activity in the range, and compares them with the previous period.",
    IconName = Icons.Users)]
```

`CustomerDataPlatformDisplayName` replaces the display name while Customer Data Platform is on, in the **Add tile** dialog and as the title of a new tile. Without it, the display name is used in both modes. Only the component's name switches; the display names of fields and measures don't.

## Branch the query

`ReportContext.CustomerDataPlatform` tells a data source or widget which mode the tile loads in. This widget counts distinct contacts, or distinct profiles through `OM_ProfileReference`:

<!-- sample: CustomerDataPlatform.cs#active-people-widget -->
```csharp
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
```

The count offers its [records](custom-widgets.md#show-records) only without Customer Data Platform, because it lists contacts and not profiles. `ToRecords` is a method of the example site that lists contacts (`Reporting/Examples/ContactRecords.cs`). To list profiles too, add a second `[RecordsPermission]` with `Availability = ReportAvailability.WithCustomerDataPlatform`, naming the application of the profiles, and read them in `LoadRecords`.

A data source reads the mode from `query.Context.CustomerDataPlatform` in `Query` or `Where`.

`ConnectionHelper.ExecuteScalarAsync` with `QueryDataParameters` sends the dates as parameters. The query text is built only from `nameof` and constants.

## Make it available in one mode only

Set `Availability` for data that doesn't exist in one of the modes:

<!-- sample: CustomerDataPlatform.cs#custom-activities-registration -->
```csharp
[assembly: RegisterReportDataSource<CustomActivitiesSource>(
    "DancingGoat.CustomActivities",
    "Custom activities",
    Description = "This data source reports the activities of the site's custom activity types.",
    IconName = Icons.LogActivity,
    Availability = ReportAvailability.WithoutCustomerDataPlatform,
    AllowAssistant = true)]
```

| `ReportAvailability` | The data source or widget |
|---|---|
| `Always` (default) | The data source or widget works in both modes. |
| `WithoutCustomerDataPlatform` | It is hidden from the **Add tile** dialog while Customer Data Platform is on. |
| `WithCustomerDataPlatform` | It is hidden from the **Add tile** dialog while Customer Data Platform is off. |

In the other mode, an existing tile shows "Not available with this site's marketing setup." and runs no query. This check comes before the permission check and the cache ([Tile messages](tile-messages.md#not-available-with-this-sites-marketing-setup)).

The data source itself is an ordinary SQL data source over Kentico's activity tables:

<!-- sample: CustomerDataPlatform.cs#custom-activities-source -->
```csharp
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
```

`SqlReportDataSource` without a type argument is the base class for a data source whose tiles have no settings. It is `SqlReportDataSource<NoReportSettings>`, so `Where` receives a `NoReportSettings`, the library's empty settings class.

## Cache and mode

Cached results are kept per mode, so turning Customer Data Platform on never shows a result loaded before it was on ([Caching and limits](caching-and-limits.md)).

### Related pages

- [Customer Data Platform](customer-data-platform.md)
- [Report context](report-context.md)
- [Example site](example-site.md)
