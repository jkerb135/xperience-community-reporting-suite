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
| Kentico tables, especially large ones | [`SqlReportDataSource` or `SqlReportDataSource<TSettings>`](sql-data-sources.md) | SQL Server groups it, with a query the library writes. |
| `ObjectQuery` results, [content items read with `ContentItemQueryBuilder`](#read-content-items), a CRM, [an external API](#read-an-external-api), a file | `RowReportDataSource<TRow>` or `RowReportDataSource<TRow, TSettings>` | The library groups it in memory. |
| An API that returns its own totals that can't be added up, such as [unique visitors](#count-unique-visitors) | `ReportDataSource` or `ReportDataSource<TSettings>` | The API groups it. You [answer each query](#answer-the-query) yourself. |

An API that returns totals can also feed a row source when its numbers do add up, such as sessions per day.

A [custom widget](custom-widgets.md) can shape rows the same way with [`ReportData`](custom-widgets.md#shape-rows-with-reportdata), when you choose the view and marketers don't.

A row source holds all the rows of a tile in memory, so prefer SQL for large Kentico tables. `TRow` can be any class: an Info object, a content type's class or your own record. `TSettings` is the class of the [settings](data-source-settings.md) marketers edit per tile. A source without settings derives from `RowReportDataSource<TRow>`, which is `RowReportDataSource<TRow, NoReportSettings>`, as the sample below does. Its `Load` still takes a `NoReportSettings` argument, the library's empty settings class. SQL has the same pair: `SqlReportDataSource` and `SqlReportDataSource<TSettings>`.

## Register it

<!-- sample: WritingADataSource.cs#new-customers-registration -->
```csharp
[assembly: RegisterReportDataSource<NewCustomersSource>(
    "DancingGoat.NewCustomers",
    "New customers",
    Description = "This data source reports store customers by the day they were created, with or without a member account.",
    IconName = Icons.UserCheckbox)]
```

The attribute goes on an assembly marked `AssemblyDiscoverable` ([Getting started › Mark the assembly with your data sources](getting-started.md#mark-the-assembly-with-your-data-sources)). The data source class is created through dependency injection, scoped to the request, so its constructor can take any registered service.

| Member | Default | Meaning |
|---|---|---|
| `identifier` (first argument) | | It must be a valid code name that is unique among data sources and widgets, ignoring case. Tiles store it, so don't change it once tiles use it. |
| `displayName` (second argument) | | This is the name in the **Add tile** dialog, and the title of a new tile. |
| `Description` | none | This is one line of plain text under the name in the **Add tile** dialog. |
| `IconName` | none | Set it to a Kentico admin icon, such as a constant of `Kentico.Xperience.Admin.Base.Icons`. |
| `Permission` | `SystemPermissions.VIEW` | A user needs this permission of the Dashboards application to see the data ([Permissions in code](developer-permissions.md)). |
| `Filters` | none | List the identifiers of the [filters](filters.md) that the data source reads. |
| `CacheMinutes` | 5 | A result stays cached for this many minutes, and 0 turns caching off ([Caching and limits](caching-and-limits.md)). |
| `MinWidth`, `MinHeight` | 2, 2 | These set the smallest tile, in grid columns and rows. |
| `DefaultWidth`, `DefaultHeight` | 4, 3 | These set the size of a new tile, which is at most 12 columns and 24 rows, and not below the minimum. |
| `Availability` | `ReportAvailability.Always` | It says whether the data source works with Customer Data Platform, without it, or both ([Customer Data Platform in code](developer-customer-data-platform.md)). |
| `AllowAssistant` | `false` | It says whether an AI assistant may read the data source's numbers and groups ([Asking AIRA about dashboards](aira-agent.md#choose-which-data-it-may-read)). It has no effect without the AIRA package. |
| `CustomerDataPlatformDisplayName` | none | This name shows instead of `displayName` while Customer Data Platform is on. |

The names and the description can be [translated](translating.md#translate-the-names-you-register).

## Write a row source

Derive from `RowReportDataSource<TRow, TSettings>`, or `RowReportDataSource<TRow>` for a source without settings, and override two methods: `Describe` names the fields and how to read each from a row, and `Load` returns the rows.

<!-- sample: WritingADataSource.cs#new-customers-source -->
```csharp
/// <summary>New store customers, read through Kentico's object API; the library groups and counts them as each tile's view asks.</summary>
/// <param name="customers">Reads store customers from the database.</param>
[RecordsPermission(CustomersApplication.IDENTIFIER)]
public sealed class NewCustomersSource(IInfoProvider<CustomerInfo> customers) : RowReportDataSource<CustomerInfo>
{
    /// <summary>
    /// Offers the creation date, whether the customer has a member account, and a count of customers. The names and email addresses show only as the
    /// records behind a number, to people who can view Kentico's Customers application.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<CustomerInfo> source) => source
        .TimeDimension("Created", "Created", customer => customer.CustomerCreatedWhen)
        .Dimension("HasAccount", "Has an account", customer => customer.CustomerMemberID > 0, ReportDimensionType.Boolean)
        .Count("Customers", "New customers")
        .Column("CreatedOn", "Created", customer => customer.CustomerCreatedWhen)
        .Column("FirstName", "First name", customer => customer.CustomerFirstName)
        .Column("LastName", "Last name", customer => customer.CustomerLastName)
        .Column("Email", "Email", customer => customer.CustomerEmail)
        .RecordsOnly();

    /// <summary>Loads the customers created in the range. Reads the database.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The customers, with only the columns that <see cref="Describe"/> reads.</returns>
    public override Task<IEnumerable<CustomerInfo>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen), nameof(CustomerInfo.CustomerMemberID), nameof(CustomerInfo.CustomerFirstName),
                nameof(CustomerInfo.CustomerLastName), nameof(CustomerInfo.CustomerEmail))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .TopN(MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
}
```

The data source class is created through dependency injection, scoped to the request, so the constructor gets `IInfoProvider<CustomerInfo>` here.

Names and email addresses are personal data, so the source calls `RecordsOnly()`: it has no Rows view, and `[RecordsPermission(CustomersApplication.IDENTIFIER)]` keeps the records behind a number to people who can view Kentico's Customers application ([Detail rows › Personal data only as records](detail-rows.md#personal-data-only-as-records)). `Load` reads the columns those records need too.

### Load the rows

`Load(context, settings, cancellationToken)` returns an `IEnumerable<TRow>`.

- It may return rows outside the range, or rows that don't match the chosen [filter](filters.md) values. The library leaves them out. Narrow the request in `Load`, as the sample does with the dates, only to be faster.
- `context` holds the range (`From`, `To`, whole days, both included), the chosen filter values and whether Customer Data Platform is on ([Report context](report-context.md)).
- It may return at most `MaxRows` rows, 50,000 by default. More makes the tile show an error, never a partial total. The rows are counted before the library narrows them.
- When you limit the request, ask for `MaxRows + 1`, as `TopN(MaxRows + 1)` does above. Asking for exactly `MaxRows` would cut rows off without anyone knowing; one row more lets the library see that there were too many.
- A tile load calls `Load` once per period, even when the view asks twice, such as a donut with its total. A [Number](views.md#number) tile compared with the previous period or the same period last year also loads that period.
- Pass `cancellationToken` to every call that takes one. It's canceled when the tile's timeout passes or the user leaves the page.

Join sources, rename or calculate fields with LINQ in `Load`, before the library shapes the rows. For example, to add each order's customer segment: `orders.Join(customers, order => order.CustomerId, customer => customer.Id, (order, customer) => new SaleRow(order.Date, customer.Segment, order.Total))`, where `SaleRow` is your own record and becomes `TRow`.

### Read content items

Content items are rows like any other. The example site's **Articles** source counts published English articles by publish date, with or without a description for search engines. Its Rows view lists their titles, to people who can view every website channel and all of its pages.

<!-- sample: ContentItems.cs#articles-registration -->
```csharp
[assembly: RegisterReportDataSource<ArticlesSource>(
    "DancingGoat.Articles",
    "Articles",
    Description = "This data source reports published English articles by publish date, with or without a description for search engines.",
    IconName = Icons.Newspaper)]
```

<!-- sample: ContentItems.cs#articles-source -->
```csharp
/// <summary>The site's published articles, read with Kentico's content item query; the library groups and counts them as each tile's view asks.</summary>
/// <param name="executor">Runs content item queries.</param>
[RecordsPermission(WebPagesApplication.IDENTIFIER)]
public sealed class ArticlesSource(IContentQueryExecutor executor) : RowReportDataSource<ArticlePage>
{
    /// <summary>Offers the publish date, whether the article has a description for search engines, a count, and the titles as detail rows.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<ArticlePage> source) => source
        .TimeDimension("Published", "Published", article => article.ArticlePagePublishDate)
        .Dimension("HasDescription", "Has a search description", article => !string.IsNullOrWhiteSpace(article.SEOFieldsDescription), ReportDimensionType.Boolean)
        .Count("Articles", "Articles")
        .Column("Title", "Title", article => article.ArticleTitle)
        .Column("Published", "Published", article => article.ArticlePagePublishDate);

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

### Read several content types

One source can list content of every content type that shares a [reusable field schema](https://docs.kentico.com/documentation/developers-and-admins/development/content-types/reusable-field-schemas). The example site's **Expiring content** source lists published content whose expiry date has passed or is near. Kentico stores no expiry date for content, so this is an example and not a source of the library.

First create the schema in Kentico's **Content types** application:

1. On the **List of reusable field schemas** tab, select **New reusable field schema** and give it the code name `ContentExpiry`.
2. On its **Fields** tab, add a field of the type **Date** with the code name `ContentExpiryExpiresOn`.
3. On the **Fields** tab of each content type whose content expires, select **Add reusable schema** and assign it.

The example site doesn't have the schema. Until you create it, a tile of this source shows an error, and the event log names the missing schema.

<!-- sample: ExpiringContent.cs#expiring-content-registration -->
```csharp
[assembly: RegisterReportDataSource<ExpiringContentSource>(
    "DancingGoat.ExpiringContent",
    "Expiring content",
    Description = "This data source reports published content whose expiry date has passed or is near, of every content type that has one.",
    IconName = Icons.Clock)]
```

<!-- sample: ExpiringContent.cs#expiring-content-source -->
```csharp
/// <summary>A published content item with its expiry date.</summary>
/// <param name="Name">The item's name in its language.</param>
/// <param name="ContentType">The name of its content type.</param>
/// <param name="ExpiresOn">The last day it is valid.</param>
/// <param name="IsExpired">Whether that day has passed.</param>
/// <param name="WorkspaceId">The workspace of a reusable item; null for others.</param>
/// <param name="ChannelId">The channel of a page, email or headless item; null for others.</param>
public sealed record ExpiringItem(string Name, string ContentType, DateOnly ExpiresOn, bool IsExpired, int? WorkspaceId, int? ChannelId);

/// <summary>
/// Published content that expires soon or already has. It finds the content types by a reusable field schema they share, so a content type you
/// add the schema to later counts without a change here.
/// </summary>
/// <param name="executor">Runs content item queries.</param>
/// <param name="metadata">Reads the names of the items.</param>
/// <param name="time">Tells which day it is on the server.</param>
[RecordsPermission]
public sealed class ExpiringContentSource(IContentQueryExecutor executor, IInfoProvider<ContentItemLanguageMetadataInfo> metadata, TimeProvider time)
    : RowReportDataSource<ExpiringItem, ExpiringContentSettings>
{
    /// <summary>The code name of the reusable field schema.</summary>
    public const string Schema = "ContentExpiry";

    /// <summary>The code name of its date field.</summary>
    public const string ExpiresOn = "ContentExpiryExpiresOn";

    /// <summary>
    /// Offers the content type, whether the item has expired, a count, and detail rows for those who can view the item's workspace or channel.
    /// There is no time dimension, because a dashboard's range never reaches past today.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<ExpiringItem> source) => source
        .Dimension("ContentType", "Content type", item => item.ContentType)
        .Dimension("IsExpired", "Has expired", item => item.IsExpired, ReportDimensionType.Boolean)
        .Count("Items", "Items")
        .Column("Name", "Name", item => item.Name)
        .Column("ContentType", "Content type", item => item.ContentType)
        .Column("ExpiresOn", "Expires on", item => item.ExpiresOn)
        .InWorkspace(typeof(ContentHubApplication), item => item.WorkspaceId)
        .InChannel(item => item.ChannelId);

    /// <summary>Loads the published items that expire within the tile's number of days, and those that already have. Reads the database.</summary>
    /// <param name="context">Not used: the setting takes the place of the range.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The items, once per language they are published in.</returns>
    public override async Task<IEnumerable<ExpiringItem>> Load(ReportContext context, ExpiringContentSettings settings, CancellationToken cancellationToken)
    {
        var today = time.GetLocalNow().Date;
        var items = await Find(found => found
            .Where(where => where.WhereLess(ExpiresOn, today.AddDays(settings.ExpiresWithinDays + 1)))
            .TopN(MaxRows + 1), cancellationToken);

        // The query gives an item's code name only; the name people see is stored once per language.
        var names = (await metadata.Get()
            .Columns(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentItemID),
                nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentLanguageID),
                nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataDisplayName))
            .WhereIn(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentItemID), items.Select(item => item.ContentItemID).Distinct().ToList())
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(
                name => (name.ContentItemLanguageMetadataContentItemID, name.ContentItemLanguageMetadataContentLanguageID),
                name => name.ContentItemLanguageMetadataDisplayName);

        return items.Select(item => new ExpiringItem(
            names.GetValueOrDefault((item.ContentItemID, item.ContentItemCommonDataContentLanguageID), item.ContentItemName),
            DataClassInfoProvider.GetDataClassInfo(item.ContentTypeName).ClassDisplayName,
            DateOnly.FromDateTime(item.GetValue<DateTime>(ExpiresOn)),
            item.GetValue<DateTime>(ExpiresOn) < today,
            Id(item, nameof(ContentItemInfo.ContentItemWorkspaceID)),
            Id(item, nameof(ContentItemInfo.ContentItemChannelID))));
    }

    /// <summary>Names the workspaces and channels that have content with an expiry date, whenever it expires. Reads the database.</summary>
    /// <param name="settings">Not used: the number of days doesn't count, because other items come into it every day.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The workspaces of reusable items, and the channels of the others.</returns>
    public override async Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(ExpiringContentSettings settings, CancellationToken cancellationToken)
    {
        var items = await Find(found => found
            .Columns(nameof(ContentItemInfo.ContentItemWorkspaceID), nameof(ContentItemInfo.ContentItemChannelID))
            .Where(where => where.WhereNotNull(ExpiresOn)), cancellationToken);
        return
        [
            .. items.Select(item => Id(item, nameof(ContentItemInfo.ContentItemWorkspaceID))).OfType<int>().Distinct().Select(id => new ReportWorkspace(typeof(ContentHubApplication), id)),
            .. items.Select(item => Id(item, nameof(ContentItemInfo.ContentItemChannelID))).OfType<int>().Distinct().Select(id => new ReportChannel(id)),
        ];
    }

    /// <summary>
    /// Finds published items of every content type with the schema, once per language, those only signed-in members can read included. Reads the
    /// database.
    /// </summary>
    /// <param name="narrow">Adds conditions, a limit or columns.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The items.</returns>
    private async Task<List<IContentQueryDataContainer>> Find(Action<ContentQueryParameters> narrow, CancellationToken cancellationToken) =>
        [.. await executor.GetResult(
            new ContentItemQueryBuilder().ForContentTypes(types => types.OfReusableSchema(Schema)).Parameters(narrow),
            item => item,
            new ContentQueryExecutionOptions { ForPreview = false, IncludeSecuredItems = true },
            cancellationToken)];

    /// <summary>Reads the ID of an item's workspace or channel.</summary>
    /// <param name="item">The item.</param>
    /// <param name="column">The column.</param>
    /// <returns>The ID, or null when the item has none.</returns>
    private static int? Id(IContentQueryDataContainer item, string column) => item.GetValue<int?>(column) is > 0 and var id ? id : null;
}
```

<!-- sample: ExpiringContent.cs#expiring-content-settings -->
```csharp
/// <summary>The settings of an Expiring content tile.</summary>
public sealed class ExpiringContentSettings : IReportSettings
{
    /// <summary>Gets or sets how many days ahead the tile looks; 0 for what expires today or has expired.</summary>
    [NumberInputComponent(Label = "Expires within (days)", ExplanationText = "Content that has already expired always counts.")]
    [RequiredValidationRule(ErrorMessage = "Enter a number from 0 to 3650.")]
    [MinimumIntegerValueValidationRule(0, ErrorMessage = "Enter a number from 0 to 3650.")]
    [MaximumIntegerValueValidationRule(3650, ErrorMessage = "Enter a number from 0 to 3650.")]
    public int ExpiresWithinDays { get; set; } = 30;
}
```

- `OfReusableSchema` finds the content types, so a type that gets the schema later counts without a code change.
- The source has no time dimension, because a dashboard's range never reaches past today. The tile ignores the range, and the setting **Expires within (days)** takes its place. With 0, it shows what expires today or has expired. Expired content always counts, and content without a date never does.
- Only published versions count. The query names no language, so an item counts once for each language it's published in.
- The query gives only an item's code name, so a second query reads the names people see from `ContentItemLanguageMetadataInfo`. It is in the namespace `CMS.ContentEngine.Internal`, which Kentico can change without notice.
- Totals are the same for everyone. The detail rows show each person only the items in the workspaces and channels they can view ([Detail rows › Filter records by workspace or channel](detail-rows.md#filter-records-by-workspace-or-channel)).
- `GetWorkspaces` runs on every load. Its query asks for the two ID columns, because `Columns` leaves out everything else. To add such a tile, a person needs **View** in every workspace and channel it returns ([Permissions in code › Workspaces](developer-permissions.md#workspaces)).

For a list of what to review, use a **Rows** view sorted by **Expires on**, ascending. For an overview, use a **Bar** by **Content type**.

### Read an external API

The example site's **Website sessions** source reads sessions and page views by channel from a web analytics service. It is a row source, because the numbers of single days add up. The site has no analytics account, so a fake answers instead of the network, with made-up numbers.

<!-- sample: Analytics/WebsiteSessionsSource.cs#website-sessions-registration -->
```csharp
[assembly: RegisterReportDataSource<WebsiteSessionsSource>(
    "DancingGoat.WebsiteSessions",
    "Website sessions",
    Description = "This data source reports sessions and page views by channel, from the web analytics service.",
    IconName = Icons.Graph,
    CacheMinutes = 15)]
```

<!-- sample: Analytics/WebsiteSessionsSource.cs#website-sessions-source -->
```csharp
/// <summary>Website sessions from the analytics service. The numbers of single days add up, so the library groups them.</summary>
/// <param name="analytics">Reads the service.</param>
public sealed class WebsiteSessionsSource(AnalyticsClient analytics) : RowReportDataSource<DailySessions>
{
    /// <summary>Offers the day, the channel, sessions, page views and pages per session.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<DailySessions> source) => source
        .TimeDimension("Date", "Date", row => row.Date)
        .Dimension("Channel", "Channel", row => row.Channel)
        .Sum("Sessions", "Sessions", row => row.Sessions, ReportFormat.Number)
        .Sum("PageViews", "Page views", row => row.PageViews, ReportFormat.Number)
        .Measure("PagesPerSession", "Pages per session",
            rows => rows.Sum(row => row.Sessions) is var sessions and > 0 ? (decimal)rows.Sum(row => row.PageViews) / sessions : null,
            ReportFormat.Number, additive: false);

    /// <summary>Loads every page of the range's sessions. Calls the service.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>One row per day and channel; more than the limit when there are too many, which the library refuses.</returns>
    public override async Task<IEnumerable<DailySessions>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        await analytics.GetSessions(context.From, context.To, MaxRows, cancellationToken);
}
```

The client reads the service:

<!-- sample: Analytics/AnalyticsClient.cs#analytics-client -->
```csharp
/// <summary>Reads a web analytics service. Any failure throws, so a tile shows an error and never a number that is too low.</summary>
/// <param name="http">The client, with the service's address.</param>
public sealed class AnalyticsClient(HttpClient http)
{
    /// <summary>Reads answers strictly: a missing field is an error instead of a 0.</summary>
    private static readonly JsonSerializerOptions strict = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    /// <summary>Reads the sessions of each day and channel, page by page. Calls the service once per page.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="maxRows">Stops after the page that passes this many rows, so the caller can tell that there are too many.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <returns>All the rows, or more than <paramref name="maxRows"/> of them.</returns>
    /// <exception cref="HttpRequestException">When the service fails, on any page.</exception>
    public async Task<IReadOnlyList<DailySessions>> GetSessions(DateOnly from, DateOnly to, int maxRows, CancellationToken cancellationToken)
    {
        var rows = new List<DailySessions>();
        for (int? page = 1; page is not null && rows.Count <= maxRows;)
        {
            var answer = await Get<SessionsPage>($"sessions?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}", cancellationToken);
            rows.AddRange(answer.Rows);
            page = answer.NextPage;
        }

        return rows;
    }

    /// <summary>Asks the service to count unique visitors per group. Calls the service once.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="groupBy">What to group by: <c>channel</c>, and one of <c>day</c>, <c>week</c> and <c>month</c>; empty for one total.</param>
    /// <param name="sort">The field to sort by, with a minus in front for largest first; null for any order.</param>
    /// <param name="limit">The most groups.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The groups; a field not grouped by is null.</returns>
    /// <exception cref="HttpRequestException">When the service fails.</exception>
    public Task<IReadOnlyList<VisitorGroup>> GetVisitors(DateOnly from, DateOnly to, IEnumerable<string> groupBy, string? sort, int limit, CancellationToken cancellationToken) =>
        Get<IReadOnlyList<VisitorGroup>>($"visitors?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&groupBy={string.Join(",", groupBy)}&sort={sort}&limit={limit}", cancellationToken);

    /// <summary>Calls the service and reads its answer.</summary>
    /// <typeparam name="T">The class of the answer.</typeparam>
    /// <param name="address">The address, written the same in every culture.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="HttpRequestException">When the service answers with an error status.</exception>
    /// <exception cref="JsonException">When the answer is empty or lacks a field.</exception>
    private async Task<T> Get<T>(FormattableString address, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<T>(address.ToString(CultureInfo.InvariantCulture), strict, cancellationToken)
            ?? throw new JsonException("The analytics service answered with nothing.");

    /// <summary>One page of sessions.</summary>
    /// <param name="Rows">The rows.</param>
    /// <param name="NextPage">The number of the next page; null on the last one.</param>
    private sealed record SessionsPage(IReadOnlyList<DailySessions> Rows, int? NextPage);
}

/// <summary>The sessions of one day and channel.</summary>
/// <param name="Date">The day.</param>
/// <param name="Channel">The channel, such as "Email".</param>
/// <param name="Sessions">The number of sessions.</param>
/// <param name="PageViews">The pages viewed in them.</param>
public sealed record DailySessions(DateOnly Date, string Channel, int Sessions, int PageViews);

/// <summary>The unique visitors of one group.</summary>
/// <param name="Visitors">The number of different people.</param>
/// <param name="Date">The first day of the group's day, week or month; null when not grouped by time.</param>
/// <param name="Channel">The group's channel; null when not grouped by it.</param>
public sealed record VisitorGroup(int Visitors, DateOnly? Date, string? Channel);
```

Register the client with the site's services. The example calls this from `AddDancingGoatServices`:

<!-- sample: Analytics/AnalyticsClient.cs#analytics-services -->
```csharp
/// <summary>Adds the analytics client. The example site has no analytics account, so a fake answers instead of the network.</summary>
/// <param name="services">The site's services.</param>
public static void AddWebsiteAnalytics(this IServiceCollection services) =>
    services.AddHttpClient<AnalyticsClient>(client => client.BaseAddress = new Uri("https://analytics.example/"))
        .ConfigurePrimaryHttpMessageHandler(() => new FakeAnalyticsHandler());
```

- **Read all pages.** The totals of the first page alone are too low, and nothing on the tile shows it.
- **Let failures throw.** A failed page makes the tile show an error and the library logs the exception ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)). Don't return the rows read so far, or an empty list.
- **Require every field.** The `strict` options refuse an answer that lacks a field. Without them, a service that renames `nextPage` would look like a service with one page.
- **Pass the cancellation token** to every call. At `ReportingOptions.TileTimeout`, 30 seconds by default, the tile gives up, and the token cancels the call to a service that doesn't answer. The timeout covers all the pages together.
- **Don't cut rows off.** When there are too many, return more than `MaxRows`, so the library refuses them. The client stops after the page that passes the limit.
- **Cache to spare the service.** `CacheMinutes = 15` keeps a result for 15 minutes. Tiles with the same view, range and filters share it; another view or range calls the service again ([Caching and limits](caching-and-limits.md#the-result-cache)).

In production, replace the fake: remove `ConfigurePrimaryHttpMessageHandler`, take the address from configuration, and add the service's sign-in, such as a header, in the `AddHttpClient` registration. Keep keys out of the code.

## Describe the fields

`Describe` receives a `RowReportDataSourceBuilder<TRow>`. Each field has a function that reads it from a row.

| Method | Declares | Rules |
|---|---|---|
| `TimeDimension(identifier, displayName, date)` | This is the date the dashboard's range filters on. Marketers see it as the date to plot a [Line](views.md#line) on. | Declare at most one. `date` returns a `DateOnly`, a `DateTime` in the server's time zone or a `DateTimeOffset`. A source without one ignores the range, and its tiles say "Not filtered by date range", unless they pick an additional date. |
| `AdditionalDate(identifier, displayName, date)` | This is a date a tile can follow instead, picked in its [**Date**](views.md#pick-the-date) field. | You can declare any number. `date` returns the same types as for `TimeDimension`. No existing tile changes. A `Load` that asks another system for a range must ask by [`context.Date`](report-context.md#the-date-a-tile-follows). |
| `Dimension(identifier, displayName, value, type, labels)` | This is a field to group by. `type` is `ReportDimensionType.Text` (default), `Number` or `Boolean`; `labels` is null by default. | Every row's value has the same type. Booleans show as "Yes" and "No". |
| `Count(identifier, displayName)` | This measure is the number of rows. | It shows as a number and is additive. |
| `CountDistinct(identifier, displayName, value)` | This measure is the number of different values, such as people. | null isn't counted, and texts that differ only in case count once. It isn't additive. |
| `Sum(identifier, displayName, value, format)` | This measure is the total of a `decimal?` value. | null counts as nothing. It is additive. |
| `Average(identifier, displayName, value, format)` | This measure is the average of a `decimal?` value. | Rows with null are left out. It isn't additive. |
| `Measure(identifier, displayName, compute, format, additive, zeroWhenEmpty)` | This is a number you [compute from a group's rows](#compute-your-own-measure). | `additive` is true by default; `zeroWhenEmpty` is the same as `additive` by default. |
| `FilterBy(filter, value)` or `FilterBy(filter, matches)` | It sets how a dashboard filter narrows the rows. | [Filter rows your own way](#filter-rows-your-own-way) explains both forms. |
| `LinksTo(filter, filterValue)` | Selecting the bar, column, slice or line of the dimension declared just before sets the filter. | `filterValue` reads the value the filter takes, such as an ID; groups where it is null have no link. The filter must be in the registration's `Filters`. Works as in [SQL data sources](sql-data-sources.md#link-a-dimension-to-a-filter). |
| `OffersFilter(filter, filterValue, displayName)` | Editors can add the dimension declared just before as a [filter of their dashboard](filters.md#offer-a-field-that-editors-add). | `filterValue` reads the value from a row; rows where it is null or empty are **(none)**. The library leaves out the other rows, so it needs no `FilterBy` and nothing in `Filters`. |
| `OnMap(countryCode)` | Lets the [Map](views.md#map) view show the dimension declared just before. | `countryCode` reads the two-letter country code of a row. Works as in [SQL data sources](sql-data-sources.md#show-a-dimension-on-a-map). |
| `Column(identifier, displayName, value, format)` | This is a column of the [Rows](views.md#rows) view. | `format` is text by default, which also fits dates and times. Return the `DateTime` or `DateOnly` itself, so each person sees it in their own time zone ([Detail rows](detail-rows.md)). Without `RecordsOnly()`, the class needs `[RecordsPermission]` ([Detail rows](detail-rows.md)). |
| `RecordsOnly()` | It offers the columns only as the records behind a number, not as a Rows view. | Use it for personal data ([Detail rows › Personal data only as records](detail-rows.md#personal-data-only-as-records)). |
| `InWorkspace(applicationType, workspaceId)` | It says which workspace a row belongs to, for single records. | `workspaceId` returns an `int?`. It needs `GetWorkspaces` ([Detail rows › Filter records by workspace or channel](detail-rows.md#filter-records-by-workspace-or-channel)). |
| `InChannel(channelId)` | It says which channel a row belongs to, for single records. | `channelId` returns an `int?`. It needs `GetWorkspaces` or a channel application in `[RecordsPermission]`. |

A data source needs at least one measure. Field identifiers are unique within the data source, ignoring case; column identifiers are unique among the columns. They're stored in tiles' views, so renaming one turns the tiles that use it into "Configure this tile".

### Rules the library applies

A row source follows the same rules as an SQL data source:

- The range applies to the time dimension, or to the additional date a tile picked. Rows without that date are left out, and grouping by date uses it.
- **None (all dates)** isn't offered for a row source with a time dimension, because `Load` is asked for the rows of a range.
- Filters declared with `FilterBy` or `OffersFilter` are applied by the library.
- Weeks start on Monday.
- Texts that differ only in case are one group, shown with the spelling read first.
- A null group value shows as "(none)".
- The average of nothing is no data, not 0.

### Describe runs at startup

The library calls `Describe` while `AddXperienceReporting` runs, on an instance created **without its constructor**: no service is injected yet and no field is set. Use only the builder and static data in it, including the functions you pass, which get what they need from the row. A `Describe` that touches an injected service fails startup with `Describe threw NullReferenceException` ([Troubleshooting](troubleshooting.md#startup-errors)). A row source runs `Describe` again for each load. The fields marketers can pick therefore can't depend on the database; settings that vary per tile, such as the chosen form, belong in [settings](data-source-settings.md).

### Measures that can't be added up

Pass `additive: false` for a measure whose values can't be summed across groups: distinct counts, averages, rates. Two groups' unique visitors can share a visitor; adding their counts counts that visitor twice. `CountDistinct` and `Average` set it for you. For such a measure the library never shows an **Other** group, line or part, which it would have to compute by adding.

`zeroWhenEmpty` says what the measure is when there is no data. By default it is the same as `additive`:

| Measure | Pass | Days without data on a [Line](views.md#line) | A [Number](views.md#number) tile without a value |
|---|---|---|---|
| Counts and sums | Nothing | 0 | 0 |
| Distinct counts | `additive: false, zeroWhenEmpty: true` | 0 | 0 |
| Averages and rates | `additive: false` | The line breaks | "No data for this range", and no comparison |

`CountDistinct` sets both for you.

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
| `TimeDimension(identifier, displayName)` | This is the date the dashboard's range filters on. | Declare at most one. A source without one ignores the range, unless a tile picks an additional date. |
| `AdditionalDate(identifier, displayName)` | This is a date a tile can follow instead. | You can declare any number. No existing tile changes. `Query` must [filter on the date the tile picked](report-context.md#the-date-a-tile-follows). |
| `Dimension(identifier, displayName, type, labels)` | This is a field to group by. `type` is `ReportDimensionType.Text` (default), `Number` or `Boolean`. | You can declare any number. `labels` runs after the query, for every non-null value. |
| `Measure(identifier, displayName, format, additive, zeroWhenEmpty)` | This is a number to show. `format` is `ReportFormat.Number`, `Percent` (0.25 shows as 25 %), `Duration` (seconds) or `Currency("USD")`. `additive` defaults to true, `zeroWhenEmpty` to the same as `additive` ([Measures that can't be added up](#measures-that-cant-be-added-up)). | Declare at least one. The format can't be `ReportFormat.Text`. |
| `Rows()` | It offers detail rows for the [Rows](views.md#rows) view. | The columns come from `GetRowColumns`. It needs `[RecordsPermission]`, and so `AppliesSelection()` ([Detail rows](detail-rows.md)). |
| `RecordsOnly()` | It offers detail rows only as the records behind a number. | There is no Rows view ([Detail rows › Personal data only as records](detail-rows.md#personal-data-only-as-records)). |
| `AppliesSelection()` | It declares that `Query` narrows rows to `query.Selection`. | It is required with `[RecordsPermission]` ([Detail rows › Data sources that answer queries themselves](detail-rows.md#data-sources-that-answer-queries-themselves)). |

Unlike a row source, your `Query` applies the range and the filters itself. When you declare an additional date, read `query.Context.Date`: null means your time dimension, an identifier means that date, and `ReportContext.AllDates` means ignore the range. **None (all dates)** is offered here only for a source without a time dimension.

### Count unique visitors

The example site's **Website visitors** source (`DancingGoat.WebsiteVisitors`) reads the same service as [Website sessions](#read-an-external-api), but visitors can't be added up: a person who visits in two months is one visitor in the total and one in each month. So the service counts each tile's groups. Checked on the example site for September 23 to December 21, 2026, the source had 399 visitors, while adding up the months gives 1,221.

<!-- sample: Analytics/WebsiteVisitorsSource.cs#website-visitors-source -->
```csharp
/// <summary>
/// Unique visitors from the analytics service. A person who comes back on another day counts once per week or month, so the numbers of
/// single days don't add up, and the service counts each tile's groups itself.
/// </summary>
/// <param name="analytics">Reads the service.</param>
public sealed class WebsiteVisitorsSource(AnalyticsClient analytics) : ReportDataSource
{
    /// <summary>Offers the date, the channel and the number of unique visitors. The identifiers are the service's own field names.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(ReportDataSourceBuilder source) => source
        .TimeDimension("date", "Date")
        .Dimension("channel", "Channel")
        .Measure("visitors", "Visitors", ReportFormat.Number, additive: false, zeroWhenEmpty: true);

    /// <summary>Passes a tile's grouping, order and limit on to the service. Calls the service once.</summary>
    /// <param name="query">What the tile shows.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The groups the service counted.</returns>
    public override async Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken)
    {
        // Only a grouping by the date has a grain; the service names it "day", "week" or "month".
        var groups = await analytics.GetVisitors(
            query.Context.From,
            query.Context.To,
            query.GroupBy.Select(group => group.Grain?.ToString().ToLowerInvariant() ?? group.Identifier),
            query.Sort is { } sort ? $"{(sort.Descending ? "-" : string.Empty)}{sort.Identifier}" : null,
            query.Limit,
            cancellationToken);

        return new ReportRows(query.ResultColumns, [.. groups.Select(group => (IReadOnlyList<object?>)[.. query.ResultColumns.Select(column => Value(group, column))])]);
    }

    /// <summary>Reads a result column from a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="column">The column: one of the described fields.</param>
    /// <returns>The value.</returns>
    private static object? Value(VisitorGroup group, string column) => column switch
    {
        "date" => group.Date,
        "channel" => group.Channel,
        _ => group.Visitors,
    };
}
```

The sample passes the tile's grouping, sort and limit on to the service, and the range from `query.Context`. It declares no filters. Its field identifiers are the service's own field names, so it can pass them on as they are. The service must start each week on Monday, as [the answer requires](#what-the-query-holds). `additive: false` keeps the library from [adding the numbers up](#measures-that-cant-be-added-up), and `zeroWhenEmpty: true` shows days without visitors as 0 on a line.

### What the query holds

`Query` receives a `ReportQuery` built from the tile's view and returns `ReportRows`. Every identifier in it is one the data source described, in the case it was declared.

| Member | Holds |
|---|---|
| `Context` | It holds the range (`From`, `To`), the date the tile follows (`Date`), the previous period, the chosen values of the filters the data source declared, and whether Customer Data Platform is on ([Report context](report-context.md)). Each filter has a list of values; keep data that matches any of them. |
| `Kind` | It is `ReportQueryKind.Aggregate` for measures, or `ReportQueryKind.Rows` for detail rows. |
| `GroupBy` | It holds 0 to 4 `ReportGrouping`s. Each has the `Identifier` of a field, and for a date the `Grain` (`ReportGrain.Day`, `Week` or `Month`). A tile groups by at most 2 fields. A field linked to a filter brings a grouping of its filter values, and a map one of country codes. Only row and SQL data sources have these two, so your own `Query` gets at most 2. The list is empty for rows. |
| `Measures` | It holds 1 to 6 measure identifiers, and it is empty for rows. |
| `Columns` | It holds the row column identifiers, and it is empty for aggregates. |
| `Selection` | For the records behind a number, it holds the values the rows must have ([Detail rows](detail-rows.md#data-sources-that-answer-queries-themselves)). It is empty otherwise. |
| `Sort` | It is a `ReportSort` (`Identifier`, `Descending`) that names one of the result columns, or null when any order will do. |
| `Limit` | Return at most this many rows. |
| `ResultColumns` | The answer must have these columns in this order. They are the groupings and then the measures, or else the row columns. |

The answer must hold exactly `ResultColumns`, in that order and spelling, at most `Limit` rows, and one value per column in each row:

- Grouping values are text, numbers, Booleans or dates (`DateOnly`, `DateTime` or `DateTimeOffset`). A time grouping holds the first day of its bucket, which is the day, the Monday of the ISO week, or the first of the month.
- Measure values are numbers. A null counts as 0, or as no value for a measure that [isn't 0 when empty](#measures-that-cant-be-added-up).
- The library refuses any other answer. The tile then shows an error, and the refusal is logged ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)).

Pass `cancellationToken` to every call that takes one. It's canceled when the tile's timeout passes or the user leaves the page; a data source that ignores it keeps the database busy after the tile has already given up.

### Which queries each view sends

A row source gets these queries too, and the library answers them.

| View | Query |
|---|---|
| Number | It is an aggregate query with the one measure, no grouping and limit 1. When the tile is compared with the previous period or the same period last year, a second query with the same view over that period follows. A target sends no second query. |
| Line | It is an aggregate query with the tile's measures, grouped by the date the tile follows at the tile's grain and sorted by date ascending. The limit is the number of days in the range. |
| Line split by a dimension | It is an aggregate query with one measure, grouped by that date and the split dimension, with no sort and limit 50,001. The library keeps the top 5 groups and adds the rest up as **Other**. For a measure that isn't additive, a second query without the date, sorted by the measure descending, limit 5, gives the 5 groups. |
| Bar or Column by the date the tile follows, without a split | It is an aggregate query with one measure, grouped by that date at the tile's grain and sorted by date ascending. As for a Line, the limit is the number of days in the range. No query is sent when the range has more than 50 periods. |
| Split Bar or Column | It is an aggregate query with one measure, grouped by the field (the date at the tile's grain) and the split dimension, with no sort and limit 50,001. For a measure that isn't additive, a second query grouped by the split dimension, sorted by the measure descending, limit 5, gives the 5 parts; unless grouped by the date, a third one grouped by the field, limit **Top N**, ranks the bars. No query is sent when the range has more than 50 periods. |
| Other Bar and Column, and Donut | It is an aggregate query with one measure, grouped by one field and sorted by the measure descending. The limit is the tile's **Top N**, or 50,001 when **Other** is on for an additive measure, because the library needs every group to add up the rest. A Donut of an additive measure without **Other** sends a second query without grouping, limit 1, for its total when the first returns as many groups as **Top N**. |
| Table | It is an aggregate query with 1 to 6 measures, grouped by 0 to 2 fields and sorted by the tile's choice (the first measure, descending, by default). The limit is the tile's **Top N**. |
| Rows | It is a Rows query with every column from `GetRowColumns`, sorted by the tile's sort column when that column still exists. The limit is the tile's **Top N**. |

The library checks the view against the description before every query, so a query never names a field the data source didn't declare. An answer of more than 50,000 groups for a split Line, Bar or Column, or for a Bar, Column or Donut with **Other**, is refused rather than folded wrongly.

### Related pages

- [SQL data sources](sql-data-sources.md)
- [Filters](filters.md)
- [Data source settings](data-source-settings.md)
- [Report context](report-context.md)
- [Testing](testing.md)
