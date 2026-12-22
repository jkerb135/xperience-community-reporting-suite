---
title: Writing a data source
parent: Developers
nav_order: 20
---

# Writing a data source

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

A data source tells the library what marketers can measure and group by, and answers the queries their tiles send. This page builds **New customers**, a data source that reads the store's customers through Kentico's object API and counts them in C#. Use this pattern for data that isn't in SQL tables, or that comes from another system; for Kentico's tables, an [SQL data source](sql-data-sources.md) writes the query for you.

## Register it

<!-- sample: WritingADataSource.cs#new-customers-registration -->
```csharp
[assembly: RegisterReportDataSource<NewCustomersSource>(
    "DancingGoat.NewCustomers",
    "New customers",
    Description = "Store customers by the day they were created, with or without a member account.",
    IconName = Icons.UserCheckbox)]
```

The attribute goes on an assembly marked `AssemblyDiscoverable` ([Getting started › Mark the assembly with your data sources](getting-started.md#mark-the-assembly-with-your-data-sources)). The data source class is created through dependency injection, scoped to the request, so its constructor can take any registered service.

| Member | Default | Meaning |
|---|---|---|
| `identifier` (first argument) | | Unique among data sources and widgets, ignoring case, and a valid code name. Tiles store it, so don't change it once tiles use it. |
| `displayName` (second argument) | | The name in the **Add tile** dialog, and the title of a new tile. |
| `Description` | none | One line under the name in the **Add tile** dialog. Plain text. |
| `IconName` | none | A Kentico admin icon, such as a constant of `Kentico.Xperience.Admin.Base.Icons`. |
| `Permission` | `SystemPermissions.VIEW` | The permission of the Dashboards application a user needs to see the data ([Permissions in code](developer-permissions.md)). |
| `Filters` | none | Identifiers of the [filters](filters.md) the data source reads. |
| `CacheMinutes` | 5 | How long a result stays cached; 0 turns caching off ([Caching and limits](caching-and-limits.md)). |
| `MinWidth`, `MinHeight` | 2, 2 | The smallest tile, in grid columns and rows. |
| `DefaultWidth`, `DefaultHeight` | 4, 3 | The size of a new tile; at most 12 columns and 24 rows, and not below the minimum. |
| `Availability` | `ReportAvailability.Always` | Whether it works with Customer Data Platform, without it, or both ([Customer Data Platform in code](developer-customer-data-platform.md)). |
| `AllowAssistant` | `false` | Whether an AI assistant may read its numbers and groups ([Asking AIRA about dashboards](aira-agent.md#choose-which-data-it-may-read)). No effect without the AIRA package. |
| `CustomerDataPlatformDisplayName` | none | The name to show instead of `displayName` while Customer Data Platform is on. |

## Describe the fields

The class derives from `ReportDataSource` (or `ReportDataSource<TSettings>` for [settings](data-source-settings.md)) and declares its fields in `Describe`:

<!-- sample: WritingADataSource.cs#new-customers-source -->
```csharp
/// <summary>
/// New store customers, counted in code rather than in SQL: reads the customers created in the range through Kentico's object API and
/// groups them as the tile's view asks.
/// </summary>
/// <param name="customers">Reads store customers from the database.</param>
public sealed class NewCustomersSource(IInfoProvider<CustomerInfo> customers) : ReportDataSource
{
    /// <summary>Offers the creation date, whether the customer has a member account, and a count of customers.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(ReportDataSourceBuilder source) => source
        .TimeDimension("Created", "Created")
        .Dimension("HasAccount", "Has an account", ReportDimensionType.Boolean)
        .Measure("Customers", "New customers", ReportFormat.Number);

    /// <summary>Counts the customers created in the query's range, grouped and sorted as the query asks. Reads the database.</summary>
    /// <param name="query">What the tile's view asks for.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Exactly the query's result columns, at most <see cref="ReportQuery.Limit"/> rows.</returns>
    public override async Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken)
    {
        // The range covers whole days: from the first day, up to but not including the day after the last.
        var created = await customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen), nameof(CustomerInfo.CustomerMemberID))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), query.Context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), query.Context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        // One row per combination of the requested groupings (0, 1 or 2), then one value per requested measure.
        var rows = created
            .GroupBy(customer => (First: GroupValue(customer, query.GroupBy.ElementAtOrDefault(0)), Second: GroupValue(customer, query.GroupBy.ElementAtOrDefault(1))))
            .Select(group => (IReadOnlyList<object?>)[
                .. new[] { group.Key.First, group.Key.Second }.Take(query.GroupBy.Count),
                .. query.Measures.Select(measure => (object?)group.Count())])
            .ToList();

        // Sort by the requested column, then keep at most the requested number of rows.
        if (query.Sort is { } sort)
        {
            int column = query.ResultColumns.ToList().IndexOf(sort.Identifier);
            rows = sort.Descending ? [.. rows.OrderByDescending(row => row[column])] : [.. rows.OrderBy(row => row[column])];
        }

        return new ReportRows(query.ResultColumns, [.. rows.Take(query.Limit)]);
    }

    /// <summary>Gives a customer's value for one grouping of the query.</summary>
    /// <param name="customer">The customer.</param>
    /// <param name="grouping">The grouping, or null when the query has fewer groupings.</param>
    /// <returns>The first day of the customer's day, week or month; whether the customer has an account; or null without a grouping.</returns>
    /// <exception cref="InvalidOperationException">When the grouping isn't one this source described.</exception>
    private static object? GroupValue(CustomerInfo customer, ReportGrouping? grouping) => grouping?.Identifier switch
    {
        null => null,
        "Created" => BucketStart(DateOnly.FromDateTime(customer.CustomerCreatedWhen), grouping.Grain ?? ReportGrain.Day),
        "HasAccount" => customer.CustomerMemberID > 0,
        _ => throw new InvalidOperationException($"New customers can't be grouped by {grouping.Identifier}."),
    };

    /// <summary>Gives the first day of the bucket a day falls in.</summary>
    /// <param name="day">The day.</param>
    /// <param name="grain">The buckets the view asked for.</param>
    /// <returns>The day itself, the Monday of its week, or the first day of its month.</returns>
    private static DateOnly BucketStart(DateOnly day, ReportGrain grain) => grain switch
    {
        // DayOfWeek counts from Sunday; report weeks start on Monday.
        ReportGrain.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
        ReportGrain.Month => new DateOnly(day.Year, day.Month, 1),
        ReportGrain.Day or _ => day,
    };
}
```

`ReportDataSourceBuilder` offers:

| Method | Declares | Rules |
|---|---|---|
| `TimeDimension(identifier, displayName)` | The date the dashboard's range filters on. Marketers see it as the date to plot a [Line](views.md#line) on. | At most one. A source without one ignores the range, and its tiles say "Not filtered by date". |
| `Dimension(identifier, displayName, type, labels)` | A field to group by. `type` is `ReportDimensionType.Text` (default), `Number` or `Boolean`. | Any number. Booleans show as "Yes" and "No". |
| `Measure(identifier, displayName, format, additive)` | A number to show. `format` is `ReportFormat.Number`, `Percent` (0.25 shows as 25 %), `Duration` (seconds) or `Currency("USD")`. | At least one. Not `ReportFormat.Text`. |
| `Rows()` | Detail rows for the [Rows](views.md#rows) view | Columns come from `GetRowColumns` ([Detail rows](detail-rows.md)). |

Identifiers are unique within the data source, ignoring case. They're stored in tiles' views, so renaming one turns the tiles that use it into "Configure this tile".

`labels` maps a raw dimension value to the text marketers see, for example a country ID to the country's name. It runs after the query, for every non-null value; null values show as "(none)".

### Describe runs at startup

The library calls `Describe` while `AddXperienceReporting` runs, on an instance created **without its constructor**: no service is injected yet and no field is set. Use only the builder and static data in it, and make `labels` delegates static. A `Describe` that touches an injected service fails startup with `Describe threw NullReferenceException` ([Troubleshooting](troubleshooting.md#startup-errors)). The fields marketers can pick therefore can't depend on the database; settings that vary per tile, such as the chosen form, belong in [settings](data-source-settings.md).

### Measures that can't be added up

Pass `additive: false` for a measure whose values can't be summed across groups: distinct counts, averages, rates. Two groups' unique visitors can share a visitor; adding their counts counts that visitor twice. For such a measure the library never shows an **Other** group or line, which it would have to compute by adding. If a [Number](views.md#number) tile asks for such a measure and the source answers with no value, such as an average of no rows, the tile says "No data for this range" and has no comparison, instead of showing 0. The [SQL data sources](sql-data-sources.md#declare-the-expressions) page declares two.

## Answer the query

`Query` receives a `ReportQuery` built from the tile's view and returns `ReportRows`. Every identifier in it is one the data source described, in the case it was declared.

| Member | Holds |
|---|---|
| `Context` | The range (`From`, `To`), the previous period, the chosen values of the filters the data source declared (a list per filter; keep data that matches any of them), and whether Customer Data Platform is on ([Report context](report-context.md)). |
| `Kind` | `ReportQueryKind.Aggregate` for measures, or `ReportQueryKind.Rows` for detail rows. |
| `GroupBy` | 0 to 2 `ReportGrouping`s: the `Identifier` of a dimension or the time dimension, and for the time dimension the `Grain` (`ReportGrain.Day`, `Week` or `Month`). Empty for rows. |
| `Measures` | 1 to 6 measure identifiers. Empty for rows. |
| `Columns` | The row column identifiers. Empty for aggregates. |
| `Sort` | A `ReportSort` (`Identifier`, `Descending`) naming one of the result columns, or null when any order will do. |
| `Limit` | The most rows to return. |
| `ResultColumns` | The columns the answer must have, in order: the groupings, then the measures; or the row columns. |

The answer must hold exactly `ResultColumns`, in that order and spelling, at most `Limit` rows, and one value per column in each row:

- grouping values are text, numbers, Booleans or dates (`DateOnly`, `DateTime` or `DateTimeOffset`); a time grouping holds the first day of its bucket: the day, the Monday of the ISO week, or the first of the month;
- measure values are numbers; null counts as 0;
- any other answer is refused: the tile shows an error and the refusal is logged ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)).

Pass `cancellationToken` to every call that takes one. It's canceled when the tile's timeout passes or the user leaves the page; a data source that ignores it keeps the database busy after the tile has already given up.

### Which queries each view sends

| View | Query |
|---|---|
| Number | Aggregate, no grouping, the one measure, limit 1. With **Compare**, a second query with the same view over the previous period. |
| Line | Aggregate, grouped by the time dimension at the tile's grain, its measures, sorted by date ascending, limit: the days in the range. |
| Line split by a dimension | Aggregate, grouped by the time dimension and the split dimension, one measure, no sort, limit 50,001. The library keeps the top 5 groups and adds the rest up as **Other**. For a measure that isn't additive, a second query without the time dimension, sorted by the measure descending, limit 5, gives the 5 groups. |
| Bar, Donut | Aggregate, grouped by one field, one measure, sorted by the measure descending, limit: the tile's **Top N**; or 50,001 when **Other** is on for an additive measure, because the library needs every group to add up the rest. A Donut of an additive measure without **Other** sends a second query without grouping, limit 1, for its total when the first returns as many groups as **Top N**. |
| Table | Aggregate, grouped by 0 to 2 fields, 1 to 6 measures, sorted by the tile's choice (the first measure, descending, by default), limit: the tile's **Top N**. |
| Rows | Rows, every column from `GetRowColumns`, sorted by the tile's sort column when it still exists, limit: the tile's **Top N**. |

The library checks the view against the description before every query, so a query never names a field the data source didn't declare. An answer of more than 50,000 groups for a split Line or a Bar or Donut with **Other** is refused rather than folded wrongly.

### Related pages

- [SQL data sources](sql-data-sources.md)
- [Data source settings](data-source-settings.md)
- [Report context](report-context.md)
- [Testing](testing.md)
