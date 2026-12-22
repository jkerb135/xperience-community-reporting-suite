---
title: Writing a data source
parent: Developers
nav_order: 20
---

# Writing a data source

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

A data source tells the library what marketers can measure and group by, and gives the numbers their tiles ask for. This page builds **New customers**, a row source: you load the store's customers through Kentico's object API, and the library narrows, groups, counts, sorts and limits them.

## Pick a base class

| Your data | Derive from | Who groups it |
|---|---|---|
| Kentico tables, especially large ones | [`SqlReportDataSource<TSettings>`](sql-data-sources.md) | SQL Server, with a query the library writes. |
| `ObjectQuery` results, [content items read with `ContentItemQueryBuilder`](#read-content-items), a CRM, a file | `RowReportDataSource<TRow, TSettings>` | The library, in memory. |
| An API that returns its own totals that can't be added up, such as users | `ReportDataSource` or `ReportDataSource<TSettings>` | The API. You [answer each query](#answer-the-query) yourself. |

An API that returns totals can also feed a row source when its numbers do add up, such as sessions per day.

A [custom widget](custom-widgets.md) can shape rows the same way with [`ReportData`](custom-widgets.md#shape-rows-with-reportdata), when you choose the view and marketers don't.

A row source holds all the rows of a tile in memory, so prefer SQL for large Kentico tables. `TRow` can be any class: an Info object, a content type's class or your own record. `TSettings` is the class of the [settings](data-source-settings.md) marketers edit per tile. A source without settings still names one, an empty class that implements `IReportSettings`, such as the example site's `NoReportSettings`. The library doesn't include such a class.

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

## Write a row source

Derive from `RowReportDataSource<TRow, TSettings>` and override two methods: `Describe` names the fields and how to read each from a row, and `Load` returns the rows.

<!-- sample: WritingADataSource.cs#new-customers-source -->
```csharp
/// <summary>New store customers, read through Kentico's object API; the library groups and counts them as each tile's view asks.</summary>
/// <param name="customers">Reads store customers from the database.</param>
public sealed class NewCustomersSource(IInfoProvider<CustomerInfo> customers) : RowReportDataSource<CustomerInfo, NoReportSettings>
{
    /// <summary>Offers the creation date, whether the customer has a member account, and a count of customers.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<CustomerInfo> source) => source
        .TimeDimension("Created", "Created", customer => customer.CustomerCreatedWhen)
        .Dimension("HasAccount", "Has an account", customer => customer.CustomerMemberID > 0, ReportDimensionType.Boolean)
        .Count("Customers", "New customers");

    /// <summary>Loads the customers created in the range. Reads the database.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The customers, with only the columns that <see cref="Describe"/> reads.</returns>
    public override Task<IEnumerable<CustomerInfo>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen), nameof(CustomerInfo.CustomerMemberID))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .TopN(MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
}
```

The data source class is created through dependency injection, scoped to the request, so the constructor gets `IInfoProvider<CustomerInfo>` here.

### Load the rows

`Load(context, settings, cancellationToken)` returns an `IEnumerable<TRow>`.

- It may return rows outside the range, or rows that don't match the chosen [filter](filters.md) values. The library leaves them out. Narrow the request in `Load`, as the sample does with the dates, only to be faster.
- `context` holds the range (`From`, `To`, whole days, both included), the chosen filter values and whether Customer Data Platform is on ([Report context](report-context.md)).
- It may return at most `MaxRows` rows, 50,000 by default. More makes the tile show an error, never a partial total. The rows are counted before the library narrows them.
- When you limit the request, ask for `MaxRows + 1`, as `TopN(MaxRows + 1)` does above. Asking for exactly `MaxRows` would cut rows off without anyone knowing; one row more lets the library see that there were too many.
- A tile load calls `Load` once per period, even when the view asks twice, such as a donut with its total. A [Number](views.md#number) tile with **Compare** also loads the previous period.
- Pass `cancellationToken` to every call that takes one. It's canceled when the tile's timeout passes or the user leaves the page.

Join sources, rename or calculate fields with LINQ in `Load`, before the library shapes the rows. For example, to add each order's customer segment: `orders.Join(customers, order => order.CustomerId, customer => customer.Id, (order, customer) => new SaleRow(order.Date, customer.Segment, order.Total))`, where `SaleRow` is your own record and becomes `TRow`.

### Read content items

Content items are rows like any other. The example site's **Articles** source counts published English articles by publish date, with or without a description for search engines. Its Rows view lists their titles.

<!-- sample: ContentItems.cs#articles-registration -->
```csharp
[assembly: RegisterReportDataSource<ArticlesSource>(
    "DancingGoat.Articles",
    "Articles",
    Description = "Published English articles by publish date, with or without a description for search engines.",
    IconName = Icons.Newspaper)]
```

<!-- sample: ContentItems.cs#articles-source -->
```csharp
/// <summary>The site's published articles, read with Kentico's content item query; the library groups and counts them as each tile's view asks.</summary>
/// <param name="executor">Runs content item queries.</param>
public sealed class ArticlesSource(IContentQueryExecutor executor) : RowReportDataSource<ArticlePage, NoReportSettings>
{
    /// <summary>Offers the publish date, whether the article has a description for search engines, a count, and the titles as detail rows.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<ArticlePage> source) => source
        .TimeDimension("Published", "Published", article => article.ArticlePagePublishDate)
        .Dimension("HasDescription", "Has a search description", article => !string.IsNullOrWhiteSpace(article.SEOFieldsDescription), ReportDimensionType.Boolean)
        .Count("Articles", "Articles")
        .Column("Title", "Title", article => article.ArticleTitle)
        .Column("Published", "Published", article => article.ArticlePagePublishDate.ToString("yyyy-MM-dd"));

    /// <summary>Loads every published English article, those only signed-in members can read included. Reads the database.</summary>
    /// <param name="context">The range; not used, because the library leaves out the articles outside it.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The articles, with only the columns that <see cref="Describe"/> reads.</returns>
    public override Task<IEnumerable<ArticlePage>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken)
    {
        var query = new ContentItemQueryBuilder()
            .ForContentType(ArticlePage.CONTENT_TYPE_NAME, parameters => parameters
                .Columns(nameof(ArticlePage.ArticleTitle), nameof(ArticlePage.ArticlePagePublishDate), nameof(ArticlePage.SEOFieldsDescription))
                .TopN(MaxRows + 1))
            .InLanguage("en", useLanguageFallbacks: false);

        // Tiles also load in the scheduled email task, where there is no request to take the language or preview mode from, so the query states them.
        return executor.GetMappedResult<ArticlePage>(query, new ContentQueryExecutionOptions { ForPreview = false, IncludeSecuredItems = true }, cancellationToken);
    }
}
```

Tiles also load in the scheduled email task, where there is no request to take the language or preview mode from. So the query states everything itself:

- `InLanguage` names the language. Without it, the query returns every language version as its own row, so an article in two languages counts twice.
- `useLanguageFallbacks: false` counts only articles that exist in that language. With fallbacks, which are on by default, an article missing in it is returned in a [fallback language](https://docs.kentico.com/documentation/developers-and-admins/configuration/languages#language-fallbacks).
- `ForPreview = false` reads published versions only. Drafts are left out.
- `IncludeSecuredItems = true` includes articles only signed-in members can read. Without it they're left out of the totals.
- `ForWebsite("channel name")`, not used here, limits the query to one website channel.
- `Columns(...)` limits what is read. Include every field `Describe` reads.

The sample uses `IContentQueryExecutor` with `ContentItemQueryBuilder`. Kentico's [`IContentRetriever`](https://docs.kentico.com/documentation/developers-and-admins/api/content-item-api/content-retriever-api#request-context-requirements) takes the channel, language and preview mode from the current request unless you pass them.

The example sets no `Permission`, so everyone with the Dashboards application's **View** permission sees its numbers and titles, those of members-only articles included. If your content is restricted, [require a permission](developer-permissions.md#require-a-permission).

## Describe the fields

`Describe` receives a `RowReportDataSourceBuilder<TRow>`. Each field has a function that reads it from a row.

| Method | Declares | Rules |
|---|---|---|
| `TimeDimension(identifier, displayName, date)` | The date the dashboard's range filters on. Marketers see it as the date to plot a [Line](views.md#line) on. | At most one. `date` returns a `DateOnly`, a `DateTime` in the server's time zone or a `DateTimeOffset`. A source without one ignores the range, and its tiles say "Not filtered by date". |
| `Dimension(identifier, displayName, value, type, labels)` | A field to group by. `type` is `ReportDimensionType.Text` (default), `Number` or `Boolean`; `labels` is null by default. | Every row's value has the same type. Booleans show as "Yes" and "No". |
| `Count(identifier, displayName)` | The number of rows. | Shown as a number. Additive. |
| `CountDistinct(identifier, displayName, value)` | The number of different values, such as people. | null isn't counted, and texts that differ only in case count once. Not additive. |
| `Sum(identifier, displayName, value, format)` | The total of a `decimal?` value. | null counts as nothing. Additive. |
| `Average(identifier, displayName, value, format)` | The average of a `decimal?` value. | Rows with null are left out. Not additive. |
| `Measure(identifier, displayName, compute, format, additive)` | A number you [compute from a group's rows](#compute-your-own-measure). | `additive` is true by default. |
| `FilterBy(filter, value)` or `FilterBy(filter, matches)` | How a dashboard filter narrows the rows. | [Filter rows your own way](#filter-rows-your-own-way). |
| `LinksTo(filter, filterValue)` | Selecting the bar, slice or line of the dimension declared just before sets the filter. | `filterValue` reads the value the filter takes, such as an ID; groups where it is null have no link. The filter must be in the registration's `Filters`. Works as in [SQL data sources](sql-data-sources.md#link-a-dimension-to-a-filter). |
| `OnMap(countryCode)` | Lets the [Map](views.md#map) view show the dimension declared just before. | `countryCode` reads the two-letter country code of a row. Works as in [SQL data sources](sql-data-sources.md#show-a-dimension-on-a-map). |
| `Column(identifier, displayName, value, format)` | A column of the [Rows](views.md#rows) view. | `format` is text by default, which also fits dates ([Detail rows](detail-rows.md)). |

A data source needs at least one measure. Field identifiers are unique within the data source, ignoring case; column identifiers are unique among the columns. They're stored in tiles' views, so renaming one turns the tiles that use it into "Configure this tile".

### Rules the library applies

A row source follows the same rules as an SQL data source:

- The range applies to the time dimension. Rows without a date are left out.
- Filters declared with `FilterBy` are applied by the library.
- Weeks start on Monday.
- Texts that differ only in case are one group, shown with the spelling read first.
- A null group value shows as "(none)".
- The average of nothing is no data, not 0.

### Describe runs at startup

The library calls `Describe` while `AddXperienceReporting` runs, on an instance created **without its constructor**: no service is injected yet and no field is set. Use only the builder and static data in it, including the functions you pass, which get what they need from the row. A `Describe` that touches an injected service fails startup with `Describe threw NullReferenceException` ([Troubleshooting](troubleshooting.md#startup-errors)). A row source runs `Describe` again for each load. The fields marketers can pick therefore can't depend on the database; settings that vary per tile, such as the chosen form, belong in [settings](data-source-settings.md).

### Measures that can't be added up

Pass `additive: false` for a measure whose values can't be summed across groups: distinct counts, averages, rates. Two groups' unique visitors can share a visitor; adding their counts counts that visitor twice. `CountDistinct` and `Average` set it for you. For such a measure the library never shows an **Other** group or line, which it would have to compute by adding. If a [Number](views.md#number) tile asks for such a measure and there is no value, such as an average of no rows, the tile says "No data for this range" and has no comparison, instead of showing 0.

Use `Sum` only for numbers that can be added. Rows that hold the number of users per day don't add up to users per month, because the same person can be in both days. The library can't detect this: the tile shows a wrong number that looks right. Load one row per visit and use `CountDistinct`, or let the API [answer the query](#answer-the-query).

## Add your own rules

The snippets below use a row record of your own, `Article(DateOnly Published, string Channel, int Visits, int Orders, IReadOnlyList<string> Tags)`.

### Compute your own measure

`Measure` gets all rows of a group as an `IReadOnlyList<TRow>` and returns a `decimal?`; null means there is no value. The list is empty when a view without groups finds no rows. A conversion rate:

`.Measure("Rate", "Conversion rate", rows => rows.Sum(r => r.Visits) is var visits and > 0 ? (decimal)rows.Sum(r => r.Orders) / visits : null, ReportFormat.Percent, additive: false)`

### Show labels instead of raw values

`labels` maps a non-null value to the text marketers see: `.Dimension("Channel", "Channel", r => r.Channel, labels: value => value.ToString() == "web" ? "Website" : "Shop")`. It runs after grouping, so two values with the same label stay two groups.

### Filter rows your own way

`FilterBy(filter, value)` keeps the rows whose value equals one of the chosen values, compared as text and ignoring case. A row where it is null is left out, and nothing is left out while the filter is at **All**: `.FilterBy("Acme.Channel", r => r.Channel)`.

When a row has several of the filter's values, pass your own rule. It gets the row and the chosen values, of which there is at least one, and isn't called at **All**:

`.FilterBy("Acme.Tag", (article, tags) => article.Tags.Any(tag => tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))`

The filter must be registered and named in the data source's `Filters` ([Filters](filters.md)). Name each filter once.

### Allow more rows

Override the `MaxRows` property: `public override int MaxRows => 200_000;`. Every row of a tile is held in memory while it loads, so raise it with care.

### Offer some columns per tile

A Rows view shows every column declared with `Column`, in declaration order. To offer only some of them for a tile's settings, override `GetRowColumns` and return `ReportColumn`s whose identifiers you declared with `Column`. The view is offered only when `Describe` declares at least one column ([Detail rows](detail-rows.md)).

### Share declarations between sources

`RowReportDataSourceBuilder<TRow>` is sealed, so add your own shorthands as extension methods in a static class:

`public static RowReportDataSourceBuilder<TRow> Money<TRow>(this RowReportDataSourceBuilder<TRow> source, string identifier, string displayName, Func<TRow, decimal?> value) => source.Sum(identifier, displayName, value, ReportFormat.Currency("USD"));`

## Answer the query

Advanced: derive from `ReportDataSource` (or `ReportDataSource<TSettings>` for [settings](data-source-settings.md)) when the other system does the grouping, such as an API whose totals can't be added up. You declare the fields in `Describe(ReportDataSourceBuilder source)` and answer each query in `Query`. The library still checks every view against the description, and calls `Describe` at startup, under the [same rules](#describe-runs-at-startup).

`ReportDataSourceBuilder` offers:

| Method | Declares | Rules |
|---|---|---|
| `TimeDimension(identifier, displayName)` | The date the dashboard's range filters on. | At most one. A source without one ignores the range. |
| `Dimension(identifier, displayName, type, labels)` | A field to group by. `type` is `ReportDimensionType.Text` (default), `Number` or `Boolean`. | Any number. `labels` runs after the query, for every non-null value. |
| `Measure(identifier, displayName, format, additive)` | A number to show. `format` is `ReportFormat.Number`, `Percent` (0.25 shows as 25 %), `Duration` (seconds) or `Currency("USD")`. `additive` defaults to true ([Measures that can't be added up](#measures-that-cant-be-added-up)). | At least one. Not `ReportFormat.Text`. |
| `Rows()` | Detail rows for the [Rows](views.md#rows) view | Columns come from `GetRowColumns` ([Detail rows](detail-rows.md)). |

Unlike a row source, your `Query` applies the range and the filters itself.

### What the query holds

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

A row source gets these queries too, and the library answers them.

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
- [Filters](filters.md)
- [Data source settings](data-source-settings.md)
- [Report context](report-context.md)
- [Testing](testing.md)
