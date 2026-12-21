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

With Customer Data Platform on:

- people are **profiles**, each linked to its contacts through `OM_ProfileReference`;
- activities still point at contacts;
- contacts from before it was turned on have no profile;
- some data isn't recorded, such as custom activities and email marketing.

## Name it for each mode

<!-- sample: CustomerDataPlatform.cs#active-people-registration -->
```csharp
[assembly: RegisterReportWidget<ActivePeopleWidget>(
    "DancingGoat.ActivePeople",
    "Active contacts",
    CustomerDataPlatformDisplayName = "Active profiles",
    Description = "People with at least one activity in the range, compared with the previous period.",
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
public sealed class ActivePeopleWidget : ReportWidget
{
    /// <summary>Counts the people active in the range and in the previous period. Reads the database twice.</summary>
    /// <param name="context">The selected range, its previous period, and whether Customer Data Platform is on.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The count for the range, compared with the previous period.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        int current = await CountPeople(context.CustomerDataPlatform, context.From, context.To, cancellationToken);
        int previous = await CountPeople(context.CustomerDataPlatform, context.PreviousFrom, context.PreviousTo, cancellationToken);
        return new KpiResult(current, previous, ReportFormat.Number);
    }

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

A data source reads the mode from `query.Context.CustomerDataPlatform` in `Query` or `Where`.

`ConnectionHelper.ExecuteScalarAsync` with `QueryDataParameters` sends the dates as parameters. The query text is built only from `nameof` and constants.

## Make it available in one mode only

Set `Availability` for data that doesn't exist in one of the modes:

<!-- sample: CustomerDataPlatform.cs#custom-activities-registration -->
```csharp
[assembly: RegisterReportDataSource<CustomActivitiesSource>(
    "DancingGoat.CustomActivities",
    "Custom activities",
    Description = "Activities of the site's custom activity types.",
    IconName = Icons.LogActivity,
    Availability = ReportAvailability.WithoutCustomerDataPlatform,
    AllowAssistant = true)]
```

| `ReportAvailability` | The data source or widget |
|---|---|
| `Always` (default) | Works in both modes. |
| `WithoutCustomerDataPlatform` | Is hidden from the **Add tile** dialog while Customer Data Platform is on. |
| `WithCustomerDataPlatform` | Is hidden from the **Add tile** dialog while it's off. |

In the other mode, an existing tile shows "Not available with this site's marketing setup." and runs no query. This check comes before the permission check and the cache ([Tile messages](tile-messages.md#not-available-with-this-sites-marketing-setup)).

The data source itself is an ordinary SQL data source over Kentico's activity tables:

<!-- sample: CustomerDataPlatform.cs#custom-activities-source -->
```csharp
/// <summary>The settings of a data source that has none.</summary>
public sealed class NoReportSettings : IReportSettings
{
}

/// <summary>Activities of custom activity types, which Kentico doesn't record while Customer Data Platform is on.</summary>
public sealed class CustomActivitiesSource : SqlReportDataSource<NoReportSettings>
{
    /// <summary>Declares the activity date, the activity type and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Activity a INNER JOIN OM_ActivityType t ON t.ActivityTypeName = a.ActivityType")
        .TimeDimension("Logged", "Logged", $"a.{nameof(ActivityInfo.ActivityCreated)}")
        .Dimension("Type", "Activity type", $"t.{nameof(ActivityTypeInfo.ActivityTypeDisplayName)}")
        .Measure("Activities", "Activities", "COUNT(*)", ReportFormat.Number);

    /// <summary>Keeps only activities of custom types.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query; not used.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    public override void Where(WhereCondition where, ReportQuery query, NoReportSettings settings) =>
        where.WhereTrue($"t.{nameof(ActivityTypeInfo.ActivityTypeIsCustom)}");
}
```

`NoReportSettings` is a settings class without fields, for an `SqlReportDataSource<TSettings>` that has no settings: the SQL base class always takes a settings type.

## Cache and mode

Cached results are kept per mode, so turning Customer Data Platform on never shows a result loaded before it was on ([Caching and limits](caching-and-limits.md)).

### Related pages

- [Customer Data Platform](customer-data-platform.md)
- [Report context](report-context.md)
- [Example site](example-site.md)
