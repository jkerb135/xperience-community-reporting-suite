---
title: Caching and limits
parent: Developers
nav_order: 100
---

# Caching and limits

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Keep dashboards fast and the database safe: results are cached per tile for a few minutes, every tile has a timeout, ranges have a maximum length, and every result has a size limit. This page lists each one and where to change it.

## The result cache

A loaded result is kept in the application's memory cache for the registration's `CacheMinutes`:

| `CacheMinutes` | Effect |
|---|---|
| 5 (default) | A result is reused for 5 minutes. |
| Any positive number | A result is reused for that many minutes. The **Orders** sample uses 15 ([SQL data sources](sql-data-sources.md#register-it)). |
| 0 | Every load runs the query. |
| Negative | It stops the site at startup with "CacheMinutes is negative; use 0 to turn caching off." |

A cached result is reused only when all of the following match the earlier load.

- The data source or widget is the same.
- The tile settings or widget properties are the same.
- The view is the same, for a data source.
- The range is the same.
- The values of the filters that the registration reads are the same.
- The Customer Data Platform mode is the same.

It isn't kept per user: the [permission](developer-permissions.md) is checked for each user before the cache is read, and every user allowed to see the tile gets the same result. A Rows tile of a data source with [`InWorkspace` or `InChannel`](detail-rows.md#filter-records-by-workspace-or-channel) is the exception: its result is cached for each set of workspaces and channels whose records people may see. Don't return results that depend on the user.

When several people load the same result at once, one query runs and the others wait for its result. If it fails, the next one tries.

Each application instance has its own cache. The cache isn't cleared when data changes; a result can be up to `CacheMinutes` old. Exports always run the query.

## Limits

| Limit | Value | Set by | When it's exceeded |
|---|---|---|---|
| Time the choices of all filters [read from the data](dashboards.md#the-choices-of-a-filter) may take when a dashboard opens | 30 seconds | `ReportingOptions.TileTimeout` | Data sources not read in time have no values in the lists until a later open; `CHOICES_FAILED` is logged. |
| Time a tile may load | 30 seconds | `ReportingOptions.TileTimeout`, 1 second to 5 minutes ([Getting started › Options](getting-started.md#options)) | The tile shows an error; `LOAD_TIMED_OUT` is logged. |
| Length of a range | 366 days, both ends included | `ReportingOptions.MaxRangeDays`, 1 to 3,650 | The load is refused before any query with "The range is longer than 366 days." |
| Range end | Today, in the server's time zone | | "The range ends after today." |
| Measures per Line or Table | 6 | | The view can't be saved. |
| Lines of a Line chart | 6 (`SeriesResult.MaxSeries`) | | The result is refused. |
| Groups of a Bar, Column or Donut | 5 to 50 including **Other** (`BreakdownResult.MaxRows`) | | The view can't be saved; a larger result is refused. |
| Periods of a Bar or Column by date | 50 (`BreakdownResult.MaxRows`) | | The tile shows [a message](tile-messages.md#too-many-periods-for-a-chart); no query runs. |
| Parts of a split Bar or Column | The 5 largest values, plus **Other** for a measure that adds up | | The rest is in **Other**, or left out. |
| Bars and parts of a widget's `GroupedResult` | 1 to 50 bars (`GroupedResult.MaxCategories`), 1 to 6 parts (`GroupedResult.MaxParts`) | | The result is refused. |
| Rows of a Map | 300 (`BreakdownResult.MaxMapRows`) | | The tile shows an error. |
| Steps of a funnel | 2 to 8 (`BreakdownResult.MinFunnelSteps`, `MaxFunnelSteps`) | | The result is refused. |
| Groups added up into **Other** | 50,000 | | The tile shows an error: narrow the range or turn **Other** off. |
| Combinations of bar and part a split Bar or Column reads | 50,000 | | The tile shows an error: narrow the range or remove the split. |
| Table columns | 10 (`TableResult.MaxColumns`) | | The result is refused. |
| Record columns of extenders | 5 for a data source, besides its own 10 | | The site stops at startup. |
| Table and Rows rows | 1 to 500 (`TableResult.MaxRows`) | | The view can't be saved; a larger result is refused. |
| Characters of a text | 1 to 10,000 (`TextResult.MaxLength`), not only white space | | A **Text** tile can't be applied with more; a widget's result is refused. |
| Export rows | 50,000 | `ReportingOptions.MaxExportRows`, 1 to 500,000 | The export is refused; nothing is downloaded. |
| Tile size | 12 columns wide, 24 rows high | | The layout is refused. |

The timeout stops waiting even when your code ignores the cancellation token, but your query keeps running until it finishes. Pass the token on.

A result over a limit is never cut short: a tile shows all of its result, or a message or an error instead. An error is logged with the reason ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)).

### Related pages

- [Getting started › Options](getting-started.md#options)
- [Custom widgets › Result shapes and their limits](custom-widgets.md#result-shapes-and-their-limits)
- [Troubleshooting](troubleshooting.md)
