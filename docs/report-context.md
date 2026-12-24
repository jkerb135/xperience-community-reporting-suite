---
title: Report context
parent: Developers
nav_order: 110
---

# Report context

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Every load gets a `ReportContext` with the range the dashboard shows, the date the tile follows, the periods to compare with, the filter values and the marketing setup. A widget receives it in `Load`; a data source reads it from `query.Context`. The library builds and checks it; you only read it.

## Read the context

This widget counts the people active in the range and in the previous period, in the setup the site uses:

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

| Member | Type | Holds |
|---|---|---|
| `From` | `DateOnly` | It is the first day of the range, in the server's time zone. The range includes it. |
| `To` | `DateOnly` | It is the last day of the range, in the server's time zone. The range includes it, and it is never after today. |
| `PreviousFrom` | `DateOnly` | It is the first day of the previous period, which has as many days as the range. |
| `PreviousTo` | `DateOnly` | It is the last day of the previous period, which is the day before `From`. |
| `LastYearFrom` | `DateOnly` | It is `From` one year earlier, with February 28 for February 29. |
| `LastYearTo` | `DateOnly` | It is `To` one year earlier, with February 28 for February 29. |
| `Date` | `string?` | It says which [date the tile follows](#the-date-a-tile-follows). It is null for the data source's time dimension, and for a widget. |
| `Filters` | `IReadOnlyDictionary<string, IReadOnlyList<string>>` | It holds the values of each filter the registration reads, keyed by identifier, ignoring case. The values are what the reader chose, what their [view](dashboard-views.md#filters-in-a-view) sets, or the tile's [fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values). Data that matches any of a filter's values is meant. A filter at **All** has no entry, unless the person is [limited](filters.md#limit-what-a-person-may-see): then it holds the allowed values. Every entry has at least one value ([Filters](filters.md#read-the-selected-values)). Code written for one value per filter must change ([Upgrade code that reads a filter](filters.md#upgrade-code-that-reads-a-filter)). |
| `CustomerDataPlatform` | `bool` | It says whether Customer Data Platform is on ([Customer Data Platform in code](developer-customer-data-platform.md)). |

For a range of the last 30 days ending December 20, 2026, `From` is November 21, `To` is December 20, `PreviousFrom` is October 22, `PreviousTo` is November 20, `LastYearFrom` is November 21, 2025 and `LastYearTo` is December 20, 2025.

`ShareOfMonthly(perMonth)` returns how much of a monthly amount, such as a target, falls into the range as a `decimal`. Each month counts by the share of its days in the range: at 3,000 per month, 7 days of a month with 30 days are 700. A widget uses it to [compare with a monthly target](custom-widgets.md#compare-a-number).

## The date a tile follows

A data source can declare more dates with `AdditionalDate`, and a marketer picks one per tile ([Views › Pick the date](views.md#pick-the-date)). `Date` says which:

| `Date` | What to do |
|---|---|
| null | Apply the range to your time dimension. A source without one ignores the range. |
| The identifier of an additional date | Apply the range to that date, and group by it when the query asks. |
| `ReportContext.AllDates` (an empty string) | Ignore the range. |

The library does this for SQL data sources and for the rows of a row source. A data source that answers queries itself reads `query.Context.Date`. A row source's `Load` that asks another system for a range must ask by that date.

`From` and `To` hold the dashboard's range whatever `Date` says.

## Query whole days

The range is a list of whole days in the server's time zone. To query a `datetime` column, include every moment of the last day: on or after `From` at midnight and before the day after `To` at midnight, as the sample does with `to.AddDays(1)`. [SQL data sources](sql-data-sources.md) do this for you, and so does the library for the rows of a [row source](writing-a-data-source.md#write-a-row-source).

## What the library has checked

Before your code runs, the library has already refused the following, with a message on the tile and without running a query:

- A range that starts after it ends is refused with "The range starts after it ends."
- A range that ends after today in the server's time zone is refused with "The range ends after today."
- A range longer than `MaxRangeDays` is refused with "The range is longer than 366 days."
- A range whose previous period would start before the first day the calendar holds is refused with "The range starts too early to compare it with a previous period."
- A chosen filter value that is neither one of the filter's options nor one the view or the dashboard opens with is refused with "A filter value is not one of the filter's options." The values of a view, those the dashboard opens with and a tile's fixed values aren't checked.

## The comparison query

For a data source, the library runs the comparison itself. A Number view compared with the previous period or the same period last year runs your `Query` a second time with a context over that period, and the same date, filters and mode. A target needs no second query. A tile set to all dates has no comparison. A widget that compares, like the one above, works out its own figure to compare with ([Custom widgets › Compare a number](custom-widgets.md#compare-a-number)).

The constructor of `ReportContext` is internal. To test code that takes a context, see [Testing](testing.md).

### Related pages

- [Filters](filters.md)
- [Custom widgets](custom-widgets.md)
- [Writing a data source › Answer the query](writing-a-data-source.md#answer-the-query)
