---
title: SQL data sources
parent: Developers
nav_order: 30
---

# SQL data sources

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

For data in Kentico's database, declare the tables and the fields, and let the library write the query: it builds a Kentico `DataQuery` for every view, with the range, the chosen filter values and your conditions. This page builds **Orders**, a data source over the store's orders with revenue in US dollars, a payment method filter and settings.

## Register it

<!-- sample: SqlDataSources.cs#orders-registration -->
```csharp
[assembly: RegisterReportDataSource<OrdersSource>(
    "DancingGoat.Orders",
    "Orders",
    Description = "This data source reports the count, revenue and customers of the Dancing Goat store's orders.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15,
    AllowAssistant = true)]
```

The library has its own **Orders** data source ([Data sources that come with the library](built-in-data-sources.md#orders)). This sample is for learning, and the two don't affect each other.

The registration works as for any data source ([Writing a data source › Register it](writing-a-data-source.md#register-it)). This one also sets the following:

- It requires the **Marketing data** permission, which is the one that the data sources that come with the library use ([Permissions in code](developer-permissions.md)).
- It reads the payment method [filter](filters.md).
- It keeps results for 15 minutes instead of 5 ([Caching and limits](caching-and-limits.md)).

## Declare the expressions

Derive from `SqlReportDataSource<TSettings>` and override `Describe(SqlReportDataSourceBuilder)`. A data source whose tiles have no settings derives from `SqlReportDataSource` instead, which is `SqlReportDataSource<NoReportSettings>`; the methods that take settings, such as `Where`, then receive a `NoReportSettings`. Name tables and columns through Kentico's Info classes. In this example, `[RecordsPermission]` lets people who can view **Orders** see the rows and list the orders behind a figure ([Detail rows](detail-rows.md#offer-the-records-behind-a-number)):

<!-- sample: SqlDataSources.cs#orders-source -->
```csharp
/// <summary>Orders of the store, read with SQL the library writes from the expressions declared here.</summary>
[RecordsPermission(OrdersApplication.IDENTIFIER)]
public sealed class OrdersSource : SqlReportDataSource<OrdersSettings>
{
    /// <summary>Declares the tables and every field with its SQL expression.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<OrderInfo>("o")
        .Join<OrderInfo, OrderStatusInfo>("s", o => o.OrderOrderStatusID, s => s.OrderStatusID)
        .LeftJoin<OrderInfo, CustomerInfo>("c", o => o.OrderCustomerID, c => c.CustomerID)
        .TimeDimension<OrderInfo>("Created", "Order date", o => o.OrderCreatedWhen)
        .Dimension<OrderStatusInfo>("Status", "Status", s => s.OrderStatusDisplayName)
        .Dimension<OrderInfo>("PaymentMethod", "Payment method", o => o.OrderPaymentMethodDisplayName)
        .Dimension<OrderInfo>("ShippingMethod", "Shipping method", o => o.OrderShippingMethodDisplayName)
        .FilterBy<OrderInfo>(PaymentMethodFilter.Identifier, o => o.OrderPaymentMethodID)
        .Count("Orders", "Orders")
        .Sum<OrderInfo>("Revenue", "Revenue", o => o.OrderGrandTotal, ReportFormat.Currency("USD"))
        .Average<OrderInfo>("AverageOrder", "Average order", o => o.OrderGrandTotal, ReportFormat.Currency("USD"))
        .CountDistinct<OrderInfo>("Customers", "Customers", o => o.OrderCustomerID)
        .Rows();
```

### Tables and fields from Kentico's classes

`From<TInfo>` names the first table, and `Join` or `LeftJoin` adds the others. Each table gets an alias. A column is a lambda that reads one property, such as `o => o.OrderCreatedWhen`, and the library writes it as `o.OrderCreatedWhen`. A renamed property breaks the build instead of a dashboard.

| Method | What it declares |
|---|---|
| `From<TInfo>(alias)` | It names the first table. The table's name is read from Kentico's class when a query is built, not at startup. |
| `Join<TFrom, TInfo>(alias, fromColumn, column)` | It adds an `INNER JOIN` of the `TInfo` table, where `column` equals `fromColumn` of a table declared before. |
| `LeftJoin<TFrom, TInfo>(alias, fromColumn, column)` | It does the same with a `LEFT JOIN`, so rows without a match stay, with NULL in the joined columns. |
| `TimeDimension<TInfo>(identifier, displayName, column)` | It declares the date the range filters on, unless a tile picks another. Declare at most one. |
| `AdditionalDate<TInfo>(identifier, displayName, column)` | It declares a date a tile can follow instead, picked in its [**Date**](views.md#pick-the-date) field. You can declare any number, and no existing tile changes. |
| `Dimension<TInfo>(identifier, displayName, column, type, labels)` | It declares a column to group by. `type` defaults to `ReportDimensionType.Text`, `labels` to null. `column` is a lambda, or the column's name as text ([Name a column by text](#name-a-column-by-text)). |
| `Count(identifier, displayName)` | It declares a measure that is `COUNT(*)`, shown as a number. |
| `CountDistinct<TInfo>(identifier, displayName, column)` | It declares a measure that is `COUNT(DISTINCT ...)`, shown as a number. NULL isn't counted, and the measure isn't additive. |
| `Sum<TInfo>(identifier, displayName, column, format)` | It declares a measure that is `SUM(...)` of the column. |
| `Average<TInfo>(identifier, displayName, column, format)` | It declares a measure that is `AVG(...)` with decimals, even for a whole-number column. Rows where the column is NULL are left out, and the measure isn't additive. |
| `FilterBy<TInfo>(filter, column)` | It narrows every query to the values chosen in a dashboard filter, compared with `column` ([Narrow by a filter](#narrow-by-a-filter)). |
| `LinksTo<TInfo>(filter, filterValue)` | It links the dimension declared just before to a dashboard filter; `filterValue` is the column that holds the filter's value ([Link a dimension to a filter](#link-a-dimension-to-a-filter)). |
| `OffersFilter<TInfo>(filter, column, displayName)` | It lets editors add the dimension declared just before as a [filter of their dashboard](#offer-a-filter-that-editors-add). |
| `OnMap<TInfo>(column)` | It lets the [Map](views.md#map) view show the dimension declared just before; `column` holds each group's two-letter country code ([Show a dimension on a map](#show-a-dimension-on-a-map)). |
| `LowerIsBetter()` | It says that less is better for the measure declared just before, such as a bounce rate. A [Number](views.md#number) tile then shows a decrease in green and an increase in red. |
| `EmptyHint(hint)` | It sets what a tile without data suggests instead of a longer range ([Say what helps when there is no data](#say-what-helps-when-there-is-no-data)). |
| `Rows()` | It turns on the Rows view, whose columns come from `GetRowColumns`. The class then needs `[RecordsPermission]` ([Detail rows](detail-rows.md)). |
| `RecordsOnly()` | It offers the same columns only as the records behind a number, not as a Rows view ([Detail rows › Personal data only as records](detail-rows.md#personal-data-only-as-records)). An extender can't call it. |
| `InWorkspace(applicationType, sql)` | It says which workspace a row belongs to, so people get the single records of the workspaces they can view ([Detail rows › Filter records by workspace or channel](detail-rows.md#filter-records-by-workspace-or-channel)). An extender can't call it. |
| `InChannel(sql)` | It does the same for the channel a row belongs to. An extender can't call it. |

`Sum` and `Average` take the `format` you give them, such as `ReportFormat.Number` or `ReportFormat.Currency("USD")`. It isn't worked out from the column.

An alias is letters, digits and underscores, and doesn't start with a digit. Each class and each alias is used once per data source. Conditions in [Where](#add-conditions) are SQL text that uses the same aliases.

### Name a column by text

A field added to a class in the administration has no property. Name its column as text instead: `Dimension<ContactInfo>("Industry", "Industry", "ContactIndustry")`. Elsewhere, `source.Columns.Of<ContactInfo>("ContactIndustry")` writes the column with its alias, for example `c.ContactIndustry`. `Columns.Of` takes a property lambda too.

A text column must be a plain name: letters, digits and underscores, not starting with a digit. Startup doesn't check that the column exists.

### Methods that take SQL text

The same builder takes SQL text where Info classes aren't enough:

| Method | SQL |
|---|---|
| `From(from)` | It is the `FROM` clause, which can hold a table, joins or a derived table, with aliases. |
| `Reads<TInfo>(alias)` | It adds nothing to the query. It names the Info class an alias in your text belongs to, such as `.From("Commerce_Order o").Reads<OrderInfo>("o")`, so lambdas, `Columns.Of`, typed joins and [extenders](extending-data-sources.md) can use the class. |
| `Join(join)` | It adds one more join, written with its keyword, after the tables declared so far. It needs a `From` before it. |
| `TimeDimension(identifier, displayName, sql)` | Pass a `datetime` or `date` column or expression. |
| `AdditionalDate(identifier, displayName, sql)` | It declares a date a tile can follow instead, as a `datetime` or `date` column or expression. |
| `Dimension(identifier, displayName, sql, type, labels)` | Pass any column or expression to group by. |
| `Measure(identifier, displayName, sql, format, additive, zeroWhenEmpty)` | Pass an aggregate expression, such as `COUNT(*)`, `SUM(...)` or `COUNT(DISTINCT ...)`. `additive` defaults to true, `zeroWhenEmpty` to the same as `additive`; for `COUNT(DISTINCT ...)` pass `additive: false, zeroWhenEmpty: true`. |
| `FilterBy(filter, sql)` | The values chosen in a filter are compared with this column or expression. |
| `LinksTo(filter, filterValue)` | It takes an expression of the filter's value for the dimension declared just before. |
| `OffersFilter(filter, valueSql, displayName)` | It takes an expression of the value of a filter that editors add, for the dimension declared just before. |
| `OnMap(countryCodeSql)` | It takes an expression of each group's two-letter country code, for the dimension declared just before. |

A data source needs a `FROM` clause from either `From<TInfo>` or `From(from)`, and only one of them: a second one stops the site at startup. Either can be followed by `Join`, `LeftJoin` and `Join(join)`. Column lambdas work with the classes declared by `From<TInfo>`, `Join`, `LeftJoin` and `Reads<TInfo>`. With typed tables, you can still pass SQL text to a field, using the aliases.

If your data source is meant to be [extended](extending-data-sources.md), declare the classes behind a text `FROM` clause with `Reads<TInfo>`.

Expressions are your code, compiled into the site; nothing a marketer types ever becomes SQL.

### When to write SQL text instead

Use `From(from)` or `Join(join)` for the tables in the following cases, because the typed methods don't cover them:

- You need `CROSS APPLY` or `OUTER APPLY`.
- You need a derived table, which is a subquery.
- You need an `ON` condition with more than one comparison, because a typed join compares one column with one column.
- You need to read the same table twice, because each class is declared once.

Use a text expression for a field that needs `CASE` or a function. This works with typed tables too.

### Mistakes in typed declarations

These stop the site at startup. The message begins `{identifier}: Describe threw ArgumentException:`, where `{identifier}` is the data source's ([Troubleshooting](troubleshooting.md#description-problems)):

| Message | Fix |
|---|---|
| `{Class} isn't declared; add it with From or a join, or name its alias with Reads, before reading its columns.` | Declare the class with `From<TInfo>`, `Join`, `LeftJoin` or `Reads<TInfo>` before the line that reads it. |
| `The column '{column}' of {Class} must be letters, digits and underscores, not starting with a digit.` | Pass the column's plain name, or use a text expression. |
| `The column '{lambda}' of {Class} must be one of its properties, such as x => x.Name.` | Read one property. For anything else, use a text expression. |
| `The alias '{alias}' of {Class} must be letters, digits and underscores, not starting with a digit.` | Change the alias. |
| `{Class} or the alias '{alias}' is declared twice; each class is read through one alias. Write a second join of the same table as text.` | Use another alias, or write the second join with `Join(join)`. |
| `From<{Class}> comes after another table; declare one table with From, then add others with Join or LeftJoin.` | Keep one `From<TInfo>`. |
| `Join a table to {Class} only after From.` or `Join a table only after From.` | Call `From<TInfo>` or `From(from)` before the first join. |
| `From(string) can't follow another table; write the whole FROM clause as text, or declare every table typed.` | Call `From` once. |
| `LinksTo('{filter}') must follow the Dimension it links.` | Call `LinksTo` directly after the `Dimension` it belongs to. |
| `OffersFilter('{filter}') must follow the Dimension it is about.` | Call `OffersFilter` directly after the `Dimension` it belongs to. |
| `The dimension '{field}' stands for the filter '{filter}' already, so it can't stand for '{other}' too.` | Keep one `LinksTo` or `OffersFilter` for each `Dimension`. |
| `OnMap must follow the Dimension it maps.` | Call `OnMap` after the `Dimension` it belongs to, before the next field. |

An offered filter must have a code name of your own that no registered filter has ([Troubleshooting](troubleshooting.md#description-problems)). A link to a filter the data source doesn't read stops the site too, with `{identifier}: the dimension '{field}' links to the filter '{filter}', which the data source doesn't read.` Name the filter in the registration's `Filters`.

### What the library writes

For each query the library builds one `SELECT` from your declarations, as follows:

- It selects the requested groupings and measures, each under a positional alias (`g0`, `g1`, `m0`, ...), so field identifiers never appear in the SQL.
- It groups the date the tile follows (the time dimension, or the additional date it picked) by day, by ISO week (bucketed to its Monday) or by the first day of its month, depending on the grain.
- Its `WHERE` clause keeps rows where that date is on or after the first day of the range and before the day after its last day, so a `datetime` column includes the whole last day. A tile set to **None (all dates)** has no condition on a date, and every SQL data source offers that choice.
- For each filter with a chosen value, it adds the condition of the filter's [`FilterBy`](#narrow-by-a-filter) with `AND`.
- It adds your conditions from [Where](#add-conditions) with `AND`.
- It applies `GROUP BY` to the groupings, `ORDER BY` to the sort column, and `TOP` to the query's limit.

It runs on its own connection, because the tiles of a dashboard load in parallel, and passes the tile's cancellation token to the database.

Average and distinct-count measures are declared with `additive: false`: two payment methods' customers can overlap, so the library never adds them up into an **Other** group ([Writing a data source › Measures that can't be added up](writing-a-data-source.md#measures-that-cant-be-added-up)). Distinct counts also have `zeroWhenEmpty: true`, so a line shows 0 for days without data instead of a gap.

## Narrow by a filter

Call `FilterBy` in `Describe` with the filter's identifier and what its values are compared with. The **Orders** data source above does it with `.FilterBy<OrderInfo>(PaymentMethodFilter.Identifier, o => o.OrderPaymentMethodID)`. With SQL text, pass the column or expression instead: `.FilterBy(ReportingFilters.Country, "co.CountryName")`. The values of the library's **Country** and **Channel** filters are code names, so compare them with `CountryInfo.CountryName` or `ChannelInfo.ChannelName`, not with an ID column such as `ContactCountryID`. Join `CMS_Country` or `CMS_Channel` to read the code name.

| Chosen in the panel | Condition |
|---|---|
| Nothing (**All**) | The library adds no condition. |
| One value | The expression must equal the value, which is sent as a query parameter. |
| Several values | The expression must be one of them (`IN`). Kentico writes a list of texts as quoted, escaped strings; SQL Server converts them for a column of numbers. |

- The filter must be in the registration's `Filters`, and the filter's `Value`s must be what the column or expression holds.
- Different filters combine with `AND`. Rows where the expression is NULL aren't read while the filter has a value.
- Name each filter once. A second `FilterBy` for the same filter stops the site at startup with `{identifier}: FilterBy names the filter '{filter}' more than once.` [`OffersFilter`](#offer-a-filter-that-editors-add) counts as one, and the message then ends with " OffersFilter counts too, because it applies its filter itself."
- `FilterBy` doesn't need to follow a `Dimension`, and it doesn't make a chart item selectable; that is [`LinksTo`](#link-a-dimension-to-a-filter).

For a condition `FilterBy` can't express, such as a nested query, override [`Where`](#add-conditions). Startup refuses a registered filter that has neither a `FilterBy` nor an overridden `Where`. It can't look inside `Where`: once you override it, even only for settings, make sure every filter without a `FilterBy` is handled there, or its tiles look filtered and show everything.

## Link a dimension to a filter

A dimension that stands for a dashboard filter can set it: marketers select a bar, column, slice or line, and the dashboard filters to that item alone. Call `LinksTo` right after the `Dimension`. The **Contacts** data source that comes with the library links and filters by its country with these three calls in `Describe`, after joining `CountryInfo` as `co`:

- `.Dimension<CountryInfo>("Country", "Country", co => co.CountryDisplayName)`
- `.LinksTo<CountryInfo>(ReportingFilters.Country, co => co.CountryName)`
- `.FilterBy<CountryInfo>(ReportingFilters.Country, co => co.CountryName)`

The dimension gives the label, the country's name; `LinksTo` gives the value the filter takes, the country's code name.

- The value must be what the filter's options use as `Value` ([Filters](filters.md#register-a-filter)). A dimension whose data holds only a name can't link to a filter whose values are IDs.
- The filter must be in the registration's `Filters`, such as `Filters = [ReportingFilters.Country]`, and the data source must narrow by it, with [`FilterBy`](#narrow-by-a-filter) or in `Where`, as for any filter.
- The query groups by the label and the value. A group whose value is NULL has no link.
- Groups with the same label and different values, such as two forms with one name, stay apart: each gets its value added in parentheses, for example "Contact Us (ContactUs2)".
- The dashboard shows the links only while it offers the filter for the tile: not when the dashboard [doesn't have it](dashboards.md#choose-the-filters) and **Filter by any chart item** is off, and not when [`ReadsFilter`](filters.md#let-a-tile-leave-a-filter-out) returns `false` for the tile's settings.

A [row source](writing-a-data-source.md#describe-the-fields) declares links too, with `LinksTo(filter, filterValue)` and a function that reads the value from a row. A custom widget sets them on its result ([Custom widgets › Link chart items to a filter](custom-widgets.md#link-chart-items-to-a-filter)).

## Offer a filter that editors add

`.Dimension("Team", "Team", "t.TeamName").OffersFilter("Acme.Team", "t.TeamCode")` lets editors add **Team** to the dashboards that want it, with [**Manage filters**](dashboards.md#choose-the-filters) in edit mode. It needs no filter class, no `FilterBy` and no `Filters` in the registration. The typed form is `OffersFilter<TInfo>(filter, column, displayName)`. The [contact city sample](extending-data-sources.md#offer-a-filter-that-editors-add-contact-city) is a complete one, and [Filters › Offer a field that editors add](filters.md#offer-a-field-that-editors-add) has the rules.

## Show a dimension on a map

To offer the [Map](views.md#map) view, call `OnMap` right after a `Dimension` that holds countries, and give it each group's ISO 3166-1 two-letter country code. Kentico's `CountryInfo.CountryTwoLetterCode` holds that code. After joining `CountryInfo` as `co`, the **Contacts** data source that comes with the library declares:

`.Dimension<CountryInfo>("Country", "Country", co => co.CountryDisplayName).OnMap<CountryInfo>(co => co.CountryTwoLetterCode)`

With text expressions, pass the code's SQL instead: `.OnMap("co.CountryTwoLetterCode")`.

- `OnMap` and `LinksTo` can both follow the same `Dimension`, in either order. A linked map lets marketers select a country to filter.
- The query also groups by the code. Lowercase codes and surrounding spaces are accepted; a group whose code is NULL or isn't two letters A to Z is listed under the map.
- A map holds at most 300 groups; more is an error on the tile.
- In a dashboard created in code, use `ReportView.Map(groupBy, measure)` ([Provisioning dashboards](provisioning-dashboards.md#views)).

A [row source](writing-a-data-source.md#describe-the-fields) has `OnMap` too, with a function that reads the country code from a row. A custom widget sets country codes on its result ([Custom widgets › Map and funnel](custom-widgets.md#map-and-funnel)). The example site's **Form leads** data source (`Reporting/Examples/FormLeadsSource.cs`) uses `OnMap` too.

## Add conditions

Override `Where` to narrow every query of a tile, for example by its settings. Add conditions to the `WhereCondition` you're given, with Kentico's usual methods:

<!-- sample: SqlDataSources.cs#orders-where -->
```csharp
/// <summary>Narrows every query to the tile's settings; the library adds the range and the FilterBy filters.</summary>
/// <param name="where">Collects the conditions.</param>
/// <param name="query">The query, with the selected filter values.</param>
/// <param name="settings">The tile's settings.</param>
public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings)
{
    if (!string.IsNullOrEmpty(settings.OrderStatus))
    {
        where.WhereEquals($"s.{nameof(OrderStatusInfo.OrderStatusName)}", settings.OrderStatus);
    }

    if (settings.PaymentMethods?.ToList() is { Count: > 0 } paymentMethods)
    {
        where.WhereIn($"o.{nameof(OrderInfo.OrderPaymentMethodID)}", paymentMethods);
    }

    if (settings.OnlyLargeOrders && settings.MinimumTotal is int minimumTotal)
    {
        where.WhereGreaterOrEquals($"o.{nameof(OrderInfo.OrderGrandTotal)}", minimumTotal);
    }
}
```

- Settings come typed in `settings` ([Data source settings](data-source-settings.md)).
- Don't repeat a filter here that [`FilterBy`](#narrow-by-a-filter) applies. For a filter it can't express, read the list of values in `query.Context.Filters` ([Filters › Read the selected values](filters.md#read-the-selected-values)).
- The conditions are joined to the range and the `FilterBy` conditions with `AND`.

## Say what helps when there is no data

A tile without data suggests a longer range. When your data source leaves data out by a rule of its own, a longer range may not help, so say what does with `EmptyHint`:

- `.EmptyHint("A search term appears once enough visitors searched for it.")`

The tile then shows its range and this sentence under "No data for this range", and an email report shows the sentence too. The hint applies to every tile of the data source, and can be the `{$key$}` of a localized text.

## Pick the table from the settings

Some data lives in a different table per object: every Form Builder form has its own table. Override `From(TSettings)` to return the table for the tile's settings; return null to use the one declared in `Describe`. The text you return replaces the whole `FROM` clause you declared, joins included, so give it the aliases your expressions use. Joins that [extenders](extending-data-sources.md) added still follow it.

<!-- sample: SqlDataSources.cs#form-entries-source -->
```csharp
/// <summary>
/// Submissions of one Form Builder form. Every form has its own table, so the table comes from the tile's settings, looked up from Kentico's
/// form and class records rather than taken from the settings' text.
/// </summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="classes">Reads the classes that hold each form's table and fields.</param>
[RecordsPermission(FormsApplication.IDENTIFIER)]
public sealed class FormEntriesSource(IInfoProvider<BizFormInfo> forms, IInfoProvider<DataClassInfo> classes) : SqlReportDataSource<FormEntriesSettings>
{
    /// <summary>Declares the submission date, a count and detail rows. Until a form is chosen, the source reads an empty table.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("(SELECT CAST(NULL AS datetime2) AS FormInserted WHERE 1 = 0) f")
        .TimeDimension("Submitted", "Submitted", "f.FormInserted")
        .Measure("Submissions", "Submissions", "COUNT(*)", ReportFormat.Number)
        .Rows();

    /// <summary>Picks the chosen form's table. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The form's table with the alias <c>f</c>, or null for the empty table when no form is chosen or the form was deleted.</returns>
    public override string? From(FormEntriesSettings settings) =>
        FindFormClass(settings) is { } formClass ? $"{formClass.ClassTableName} f" : null;
```

The declared `From` here is an empty derived table with the same alias and columns, so a tile without a form chosen yet reads nothing instead of failing. The table name is looked up from Kentico's form and class records; the setting only names the form, and an unknown form name finds nothing.

The settings class of this data source is a drop-down of the site's forms, required:

<!-- sample: SqlDataSources.cs#form-entries-settings -->
```csharp
/// <summary>The settings of a form submissions tile: which form to read.</summary>
public sealed class FormEntriesSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the form.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(FormOptionsProvider), Placeholder = "Choose a form")]
    [RequiredValidationRule(ErrorMessage = "Choose a form.")]
    public string? FormName { get; set; }
}

/// <summary>Lists the Form Builder forms the user can view for the Form drop-down.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="permissions">Evaluates the user's access to the forms' workspaces.</param>
public sealed class FormOptionsProvider(IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users, IWorkspacePermissionEvaluator permissions)
    : IDropDownOptionsProvider
{
    /// <summary>Gives one option per form, by display name. Reads the database.</summary>
    /// <returns>The options; the value is the form's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await forms.ListViewable(users, permissions))
            .Select(form => new DropDownOptionItem { Value = form.FormName, Text = form.FormDisplayName });
}
```

The data source also overrides `GetWorkspaces`, so only people who can view the form's workspace can add its tiles or change their form, or see its submissions, and the drop-down offers only those forms ([Permissions in code › Workspaces](developer-permissions.md#workspaces)).

`From(TSettings)` runs for every query, so it may read the database. Return only names you looked up yourself, never text from the settings.

The library comes with a [Form submissions](built-in-data-sources.md#form-submissions) data source that does this; this sample shows how to build one like it.
{: .developer }

## Leave test traffic out of your own queries

The library applies the site's [test traffic rule](test-traffic.md) to its **Activities** data source, including the fields that [extenders](extending-data-sources.md) add to it. A query of your own over `OM_Activity` counts test traffic until you call `TestTraffic.LeaveOut`. `TestTraffic` is in the `XperienceCommunity.Reporting` namespace, and you get it through dependency injection after `AddXperienceReporting`. This [custom widget](custom-widgets.md) counts the page visits of the range without test traffic. `GetCountAsync` is in the `CMS.DataEngine.Query` namespace.

<!-- sample: TestTraffic.cs#page-visits -->
```csharp
/// <summary>Counts the page visits of the range without test traffic.</summary>
/// <param name="testTraffic">Applies the site's test traffic rule.</param>
/// <param name="activities">Reads activities.</param>
public sealed class PageVisitsWidget(TestTraffic testTraffic, IInfoProvider<ActivityInfo> activities) : ReportWidget
{
    /// <summary>Counts the visits. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The number of visits.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        var where = new WhereCondition()
            .WhereEquals(nameof(ActivityInfo.ActivityType), PredefinedActivityType.PAGE_VISIT)
            .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(ActivityInfo.ActivityCreated), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        await testTraffic.LeaveOut(where, nameof(ActivityInfo.ActivityID), cancellationToken);

        int count = await activities.Get().Where(where).GetCountAsync(cancellationToken);

        return new KpiResult(count, previousValue: null, ReportFormat.Number);
    }
}
```

Register it like any widget ([Custom widgets › Register a widget](custom-widgets.md#register-a-widget)):

<!-- sample: TestTraffic.cs#page-visits-registration -->
```csharp
[assembly: RegisterReportWidget<PageVisitsWidget>(
    "DancingGoat.PageVisits",
    "Page visits without test traffic",
    Description = "This tile counts the page visits of the range without the site's test traffic.",
    IconName = Icons.Eye,
    Permission = ReportingPermissions.MarketingData,
    CacheMinutes = 0)]
```

`LeaveOut(where, activityIdColumn, cancellationToken)` reads the rule from the database and adds one condition to `where`, joined with `AND`: the ID in `activityIdColumn` must be among the activities that the rule keeps. It adds nothing when there is no rule.

- `activityIdColumn` is the column with the activity's ID in your query, such as `ActivityID`, or `a.ActivityID` when your SQL gives `OM_Activity` the alias `a`. It becomes SQL, so never pass text from a user.
- It throws `System.Text.Json.JsonException` when the stored rule can't be read. Don't catch it and show a number: the number would include test traffic. Let it reach the library, and the tile shows an error.
- It throws `ArgumentNullException` when `where` is null, and `ArgumentException` when the column is null or blank.
- **Set `CacheMinutes = 0`,** as above, or accept old numbers. The library adds the rule to the cache key of its own Activities data source only, so a cached result of your widget or data source follows a changed rule only after `CacheMinutes` (5 by default).
- Your tile doesn't say **Test traffic left out**, and its export and email don't either. Say it yourself where readers need to know.
- `LeaveOut` is asynchronous. The [`Where`](#add-conditions) method of an SQL data source is synchronous, so it can't await the call ([Known limitations](known-limitations.md#test-traffic)). Use a custom widget, or a data source whose load is asynchronous.

## Why values can't inject SQL

Marketers choose settings, filter values and ranges, and none of them can become SQL:

- **The range** is two `DateTime` parameters.
- **`FilterBy`** sends one chosen value as a query parameter. Several values go into a list, and Kentico writes a list of texts into the query as quoted, escaped strings.
- **Your conditions** pass values through `WhereEquals`, `WhereIn`, `WhereGreaterOrEquals` and the other `WhereCondition` methods. A single value is sent as a parameter; a list of texts given to `WhereIn` is quoted and escaped. Don't build condition text from values with `Where(string)` or string interpolation.
- **Field identifiers, groupings and sorts** in a query are checked against your description before the SQL is built: a query naming a field you didn't declare throws, and the tile shows an error. Sorting uses the positional alias, never the identifier.
- **Row columns** come from your `GetRowColumns`, never from the request.
- **Filter values** are checked against the filter's options first.

The rest of the SQL, the tables and the expressions, comes from your compiled code.

### Related pages

- [Writing a data source](writing-a-data-source.md)
- [Extending a data source](extending-data-sources.md)
- [Data source settings](data-source-settings.md)
- [Filters](filters.md)
- [Detail rows](detail-rows.md)
