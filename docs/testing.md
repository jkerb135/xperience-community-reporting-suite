---
title: Testing
parent: Developers
nav_order: 120
---

# Testing

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Catch a broken registration in a test run instead of at the site's startup: one call checks every data source, widget and filter registration, and runs every `Describe`, exactly as the site does. You need no database and no running site. Then test the answers of a data source with queries of your own.

## Check the registrations

<!-- sample: Testing.cs#registrations-check -->
```csharp
/// <summary>Checks the site's report registrations without starting the site.</summary>
public static class ReportRegistrationsCheck
{
    /// <summary>
    /// Reads every data source, widget and filter registration of the discoverable assemblies and runs each data source's
    /// <c>Describe</c>, exactly as the site does at startup. Needs no database.
    /// </summary>
    /// <exception cref="InvalidOperationException">When a registration or description is invalid; the message lists every problem.</exception>
    public static void Run() => new ServiceCollection().AddXperienceReporting();
}
```

Call it from a test:

- It succeeds when every registration is valid.
- It throws `InvalidOperationException` listing every problem at once otherwise, with the same text as the startup error ([Troubleshooting › Startup errors](troubleshooting.md#startup-errors)).

It also checks [system dashboard](provisioning-dashboards.md#system-dashboards) registrations: a valid and unique code name and a concrete class. It doesn't run `Define`, so a definition that can't be stored shows only in the event log.

It reads the registrations of the assemblies marked `AssemblyDiscoverable` that are loaded or referenced, so the test project must reference the project with your registrations. On the example site the check finds the thirteen sample data sources and custom widgets and the two sample filters.

The call checks the following:

- Identifiers must be valid code names and unique, and the filters that registrations name must be registered. A filter class derived from the one under an identifier [replaces it](filters.md#replace-a-filter-of-the-library) instead of counting as a duplicate.
- Every `FilterBy` must name a filter of the registration, and only once. In an SQL data source, each filter of the registration needs a `FilterBy` unless the data source overrides `Where`.
- The display names, permissions, sizes, `CacheMinutes` and `Availability` of the registrations must be valid.
- Every class must be concrete and derive from the right base class.
- Every `Describe` runs. It must declare at most one time dimension, at least one measure, unique field identifiers and no text measures, and its currency codes must be valid. An SQL data source also needs its SQL expressions and `From`.

## Test a data source or widget

`ReportContext` and `ReportQuery` have public constructors, so a test can ask your data source the question a tile would ask. For a widget, call `Load` with a `ReportContext` of your own. This check asks the sample **New customers** data source for January's customers by week:

<!-- sample: Testing.cs#query-check -->
```csharp
/// <summary>Checks one answer of the New customers data source.</summary>
public static class NewCustomersSourceCheck
{
    /// <summary>Asks for January's new customers by week, as a Line view does. Reads the database.</summary>
    /// <param name="customers">Reads store customers.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <exception cref="InvalidOperationException">When a row isn't in the range, or the rows aren't in order.</exception>
    public static async Task Run(IInfoProvider<CustomerInfo> customers, CancellationToken cancellationToken)
    {
        var january = new ReportContext(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform: false);
        var query = new ReportQuery(january, ReportQueryKind.Aggregate, [new ReportGrouping("Created", ReportGrain.Week)], ["Customers"], [],
            new ReportSort("Created", Descending: false), limit: 31);

        var answer = await new NewCustomersSource(customers).Query(query, cancellationToken);

        // January 1, 2026 is a Thursday, so the first week starts on December 29.
        var weeks = answer.Rows.Select(row => (DateOnly)row[0]!).ToList();
        if (weeks.Any(week => week < new DateOnly(2025, 12, 29) || week > january.To) || !weeks.SequenceEqual(weeks.Order()))
        {
            throw new InvalidOperationException("New customers answered with other weeks than January's, or out of order.");
        }
    }
}
```

A data source that reads Kentico's database needs a test with Xperience running against a development database. One that reads something else, such as your own API client, can be tested with a fake of that. On a row source, `Query` also narrows the loaded rows to the range and filters, so a test can return rows outside them.

What the constructors take:

| Type | Parameters |
|---|---|
| `ReportContext` | It takes the first and last day, the selected filter values by filter identifier (an `IReadOnlyDictionary<string, IReadOnlyList<string>>`), and whether Customer Data Platform is on. Leave a filter out for **All**, and give every entry at least one value. The previous period and the same period last year are worked out from the range. |
| `ReportQuery` | It takes the context, `ReportQueryKind.Aggregate` or `Rows`, the groupings and measures (for `Aggregate`) or the columns (for `Rows`), the sort and the limit. |

The library also refuses answers with other columns than `query.ResultColumns`, or with more rows than `query.Limit`. Check both when you build the rows yourself.

### Related pages

- [Troubleshooting](troubleshooting.md)
- [Getting started › What is checked at startup](getting-started.md#what-is-checked-at-startup)
- [Example site](example-site.md)
