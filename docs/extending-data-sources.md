---
title: Extending a data source
parent: Developers
nav_order: 35
---

# Extending a data source

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add dimensions, measures, joins, filters, conditions and record columns to an SQL data source someone else wrote, including the ones that come with the library, without copying its source code. It works like Kentico's `PageExtender` for administration pages: you write a class that derives from `SqlReportDataSourceExtender`, or `SqlReportDataSourceExtender<TSettings>` for one with settings, and register it for the data source's identifier. This page adds **New or returning**, **Repeat orders** and a setting to the library's **Orders** data source, then adds **Job title** and the date **Last change** to **Contacts** and leaves your own company's people out of its tiles. Then it lets an **Orders** tile count only overdue orders, and last it gives **Contacts** and **Activities** a **Marketing team** to group and filter by.

## Extend or write your own

| Extend the data source when | [Write your own](writing-a-data-source.md) when |
|---|---|
| Marketers should find the new field in the data source they already use, next to its other fields. | The figures are about something else, or a row of the data means something else. |
| Every tile of it should follow an extra condition, or marketers should choose one per tile with a [setting](#add-settings). | A condition of the data source has to be removed or loosened. |
| The new data is for the same people as the data source's own. | The new data needs a stricter permission, or AIRA may read the data source but must not read your data. |
| The data source is an [SQL data source](sql-data-sources.md). | It is a row source or answers queries itself. |

An extender only adds. The data source's own fields, tables, permission, settings and conditions stay as they are.

## Add fields and a measure to Orders

An extender has two parts: the registration and the class.

### Register the extender

<!-- sample: DataSourceExtenders.cs#returning-customers-registration -->
```csharp
[assembly: RegisterReportDataSourceExtender<ReturningCustomersExtender>("DancingGoat.ReturningCustomers", "XperienceReporting.Orders")]
```

The first argument is the extender's identifier: a valid code name, unique among extenders. The second is the identifier of the data source to extend ([Use them in code](built-in-data-sources.md#use-them-in-code) lists the library's).

Put the attribute in an assembly marked `AssemblyDiscoverable`, as for a data source ([Getting started](getting-started.md#mark-the-assembly-with-your-data-sources)). Attributes in other assemblies are ignored without an error. You don't register the class for dependency injection; `AddXperienceReporting` does it, with a scoped lifetime.

The attribute also has two properties:

| Property | Default | What it does |
|---|---|---|
| `Filters` | Empty | Identifiers of registered [filters](filters.md) that tiles follow because of this extender ([Add a filter](#add-a-filter)). |
| `Order` | 0 | When the extender runs among the data source's extenders ([Several extenders](#several-extenders)). |

### Describe what you add

<!-- sample: DataSourceExtenders.cs#returning-customers-extender -->
```csharp
/// <summary>Lets Orders tiles tell a customer's first order from the later ones, and count only one of the two.</summary>
public sealed class ReturningCustomersExtender : SqlReportDataSourceExtender<ReturningCustomersSettings>
{
    /// <summary>Counts the customer's earlier orders beside each order, and adds a field and a measure from the count.</summary>
    /// <param name="source">The Orders data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Join("OUTER APPLY (SELECT COUNT(*) AS Orders FROM Commerce_Order previous"
            + $" WHERE previous.OrderCustomerID = {source.Columns.Of<OrderInfo>(order => order.OrderCustomerID)}"
            + $" AND previous.OrderID < {source.Columns.Of<OrderInfo>(order => order.OrderID)}) dancingGoatEarlier")
        .Dimension("CustomerType", "New or returning", "CASE WHEN dancingGoatEarlier.Orders = 0 THEN 'First order' ELSE 'Returning customer' END")
        .Measure("RepeatOrders", "Repeat orders", "SUM(CASE WHEN dancingGoatEarlier.Orders > 0 THEN 1 ELSE 0 END)", ReportFormat.Number);

    /// <summary>Keeps the orders the tile asks for.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Not used.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings of this extender.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, ReturningCustomersSettings settings)
    {
        if (settings.CustomerType == ReturningCustomersSettings.First)
        {
            where.WhereEquals("dancingGoatEarlier.Orders", 0);
        }
        else if (settings.CustomerType == ReturningCustomersSettings.Returning)
        {
            where.WhereGreaterThan("dancingGoatEarlier.Orders", 0);
        }
    }
}
```

Marketers now find **New or returning** among the fields of **Orders** and **Repeat orders** among its measures. They come after the data source's own.

- `source.Columns.Of<OrderInfo>(...)` writes a column with the alias the data source reads orders through, here `o.OrderCustomerID`. You don't need to know the alias.
- `Join(string)` adds a join, written with its keyword, after the data source's tables. `OUTER APPLY` with `COUNT(*)` gives one row for every order, so no order is counted twice.
- `Dimension` and `Measure` take SQL text and can use the alias of your join.
- An order counts as a repeat order when the same customer has an order with a lower ID, whatever its status or date. An order without a customer counts as a first order.
- `Where` keeps the orders the tile's setting asks for ([Add settings](#add-settings)).

`Describe` takes the same [builder](sql-data-sources.md#declare-the-expressions) as a data source, apart from `From`, `Rows`, `RecordsOnly`, `InWorkspace` and `InChannel`.

## Add settings

To let marketers choose something per tile, derive from `SqlReportDataSourceExtender<TSettings>`, as `ReturningCustomersExtender` above does, and override the `Where` that receives the settings. The settings class is written like a [data source's settings class](data-source-settings.md#write-the-settings-class):

<!-- sample: DataSourceExtenders.cs#returning-customers-settings -->
```csharp
/// <summary>What <see cref="ReturningCustomersExtender"/> adds to the settings of an Orders tile.</summary>
public sealed class ReturningCustomersSettings : IReportSettings
{
    /// <summary>The value for first orders.</summary>
    public const string First = "first";

    /// <summary>The value for later orders.</summary>
    public const string Returning = "returning";

    /// <summary>Gets or sets which orders count; empty for all of them.</summary>
    [DropDownComponent(Label = "New or returning customers", Options = ";All orders\r\nfirst;First orders\r\nreturning;Orders of returning customers")]
    public string CustomerType { get; set; } = string.Empty;
}
```

An **Orders** tile now has **New or returning customers** in its properties panel. `Where` receives the chosen value, typed, and narrows the tile. Settings can change conditions only: `Describe` doesn't receive them, so the fields are the same for every tile.

| What | How it works |
|---|---|
| Place in the panel | After the data source's own settings, under the same heading. Put a `FormCategory` attribute on your class to give its settings a heading of their own. `Order` places a setting among those of your class; it doesn't move it above the data source's settings. |
| Storage | Per tile, together with the data source's settings. |
| Tiles that already exist | They use the defaults of your properties. Make the default change nothing, as the empty **All orders** does, so that adding the extender doesn't change what tiles show. A required setting without a default makes existing tiles ask to be configured. |
| Validation | Kentico's [validation rules](data-source-settings.md#validation-rules) and [visibility conditions](data-source-settings.md#visibility-conditions) work, and are [checked on save and on load](data-source-settings.md#what-is-checked-on-save-and-on-load) like those of a data source. |
| Names | A setting's name, ignoring case, must differ from those of the data source and of its other extenders, or the site stops at startup. |
| A shared class | Two extenders of one data source may use the same settings class on purpose. Its settings show once, and both extenders get the same values. |
| Removing the extender | Its settings are ignored, and the tiles keep loading. A tile whose view uses one of its fields still asks to be configured ([Remove an extender](#remove-an-extender)). |

In code, set them with `ExtenderProperties`, both for [dashboards created in code](provisioning-dashboards.md#define-and-create-a-dashboard) and for [ready-made tiles](ready-made-tiles.md#add-a-ready-made-tile).

## Add a column and a condition to Contacts

This extender adds a column of the contact and another date to **Contacts**, and narrows every Contacts tile. A Contacts tile can then follow **Last change** instead of **Created**, picked in its [**Date**](views.md#pick-the-date) field. Tiles that don't pick it stay as they are.

<!-- sample: DataSourceExtenders.cs#contact-details-registration -->
```csharp
[assembly: RegisterReportDataSourceExtender<ContactDetailsExtender>("DancingGoat.ContactDetails", "XperienceReporting.Contacts")]
```

<!-- sample: DataSourceExtenders.cs#contact-details-extender -->
```csharp
/// <summary>Adds the job title and the date of the last change to Contacts tiles, and leaves the company's own people out of all of them.</summary>
public sealed class ContactDetailsExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the job title, by the name of its column, and a date a tile can follow instead of the day the contact was created.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Dimension<ContactInfo>("JobTitle", "Job title", "ContactJobTitle")
        .AdditionalDate<ContactInfo>("Changed", "Last change", contact => contact.ContactLastModified);

    /// <summary>Keeps contacts without an email address, and those whose address isn't the company's.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Writes the columns of the contact.</param>
    /// <param name="query">Not used.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query)
    {
        string email = columns.Of<ContactInfo>(contact => contact.ContactEmail);
        where.WhereNull(email).Or().WhereNotEndsWith(email, "@dancinggoat.example");
    }
}
```

### Name a column by text

`Dimension<ContactInfo>("JobTitle", "Job title", "ContactJobTitle")` names the column as text. That is how you reach a field added to a class in the administration, which has no property. `ContactJobTitle` is a standard column used here as an example; put your field's column name in its place.

- The name is letters, digits and underscores, and doesn't start with a digit. SQL text is refused.
- For a measure, a date or a condition, write the column with `source.Columns.Of<ContactInfo>("...")` or `columns.Of<ContactInfo>("...")`.
- Startup doesn't check that the column exists. A wrong name, or a field that an environment doesn't have yet, fails when a tile queries it.

### Narrow every tile

`Where` adds conditions to every query of the data source: every tile, its previous period, its detail rows and its export. Each extender's conditions are joined with `AND` to the data source's conditions and to the other extenders', so an `OR` inside yours can't let in rows that the others leave out.

The `IS NULL` part matters. Anonymous contacts have no email address, and in SQL a comparison with NULL, `NOT LIKE` included, isn't true. Without `WhereNull`, the condition would remove every anonymous contact along with your own people.

Pass values through the condition's `Where...` methods, such as `WhereEquals` and `WhereNotEndsWith`, so they can't become SQL ([Why values can't inject SQL](sql-data-sources.md#why-values-cant-inject-sql)).

### Use a service in a condition

`Where` runs on an instance from dependency injection, so the extender's constructor can take services. `Describe` can't use them: at startup it runs on an instance created without its constructor, so it must use only the builder and static data.

Results are [cached](caching-and-limits.md#the-result-cache) for all users together. Don't make a condition depend on who is looking; to limit what each person sees, use a [filter limit](filters.md#limit-what-a-person-may-see). A value your service gives can also stay in cached results for the data source's `CacheMinutes`.

## Narrow by age: overdue orders

This extender adds the setting **Older than (days)** to **Orders** tiles. Kentico stores no due date for orders, so here an order is overdue when it's unpaid and older than that number of days.

<!-- sample: OverdueOrders.cs#overdue-orders-registration -->
```csharp
[assembly: RegisterReportDataSourceExtender<OverdueOrdersExtender>("DancingGoat.OverdueOrders", "XperienceReporting.Orders")]
```

<!-- sample: OverdueOrders.cs#overdue-orders-extender -->
```csharp
/// <summary>Lets an Orders tile count only orders placed longer ago than a number of days.</summary>
/// <param name="time">Tells which day it is on the server, whose time zone orders are stored in.</param>
public sealed class OverdueOrdersExtender(TimeProvider time) : SqlReportDataSourceExtender<OverdueOrdersSettings>
{
    /// <summary>Adds no fields: the setting only narrows the orders.</summary>
    /// <param name="source">Not used.</param>
    public override void Describe(SqlReportDataSourceBuilder source)
    {
    }

    /// <summary>Keeps the orders that are older than the tile's number of days; all of them when it has none.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Writes the columns of the order.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings of this extender.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, OverdueOrdersSettings settings)
    {
        if (settings.OlderThanDays is { } days)
        {
            // Whole days: with 14, an order placed at any time 14 days ago isn't overdue yet.
            where.WhereLessThan(columns.Of<OrderInfo>(order => order.OrderCreatedWhen), time.GetLocalNow().Date.AddDays(-days));
        }
    }
}
```

<!-- sample: OverdueOrders.cs#overdue-orders-settings -->
```csharp
/// <summary>What <see cref="OverdueOrdersExtender"/> adds to the settings of an Orders tile.</summary>
public sealed class OverdueOrdersSettings : IReportSettings
{
    /// <summary>Gets or sets how many days old an order is at most without counting; null for orders of any age.</summary>
    [NumberInputComponent(Label = "Older than (days)", ExplanationText = "Leave empty for orders of any age.")]
    [MinimumIntegerValueValidationRule(0, ErrorMessage = "Enter a number from 0 to 3650.")]
    [MaximumIntegerValueValidationRule(3650, ErrorMessage = "Enter a number from 0 to 3650.")]
    public int? OlderThanDays { get; set; }
}
```

- `Describe` is empty, because the extender only adds a setting and a condition.
- `TimeProvider` comes from dependency injection ([Use a service in a condition](#use-a-service-in-a-condition)). It gives the server's day.
- Days are whole. With 14, an order placed 14 days ago isn't overdue yet.
- An empty setting means orders of any age, so existing tiles don't change.

To show overdue orders, a marketer sets up a tile:

1. Add an **Orders** tile.
2. In **Order statuses**, choose the unpaid statuses, in Dancing Goat **Pending** and **Payment failed**. Kentico doesn't store which statuses mean paid.
3. Set **Older than (days)**.
4. Set **Date** to **None (all dates)**. Otherwise the dashboard's range leaves out old orders.
5. To list the orders, use a **Rows** view sorted by **Order date**, ascending.

## Group and filter by something of your own: marketing teams

Teams, regions, segments and the like are different on every site, so the library has none of them. You add them with one extender for each data source that should know them. This sample gives **Contacts** and **Activities** two fields: the contact's **State**, and the **Marketing team** that looks after it. One team has Pennsylvania, Ohio and Virginia.

The fields, their filters and their record columns are written once, for both data sources:

<!-- sample: MarketingTeams.cs#marketing-team-fields -->
```csharp
/// <summary>What the Contacts and Activities data sources get in common: the contact's state and the marketing team that looks after it.</summary>
internal static class MarketingTeams
{
    /// <summary>The identifier of the filter for the contact's state.</summary>
    public const string StateFilter = "DancingGoat.State";

    /// <summary>The identifier of the filter for the marketing team.</summary>
    public const string TeamFilter = "DancingGoat.MarketingTeam";

    /// <summary>The team for Pennsylvania, Ohio and Virginia.</summary>
    public const string UsaEast = "USA - PA, OH, VA";

    /// <summary>Everyone else, also contacts without a state.</summary>
    public const string Other = "Other";

    /// <summary>Joins the contact's state, and offers it and the team to group by, to filter by and to read in the records.</summary>
    /// <param name="source">A data source that reads <see cref="ContactInfo"/>.</param>
    /// <returns>The builder.</returns>
    public static SqlReportDataSourceBuilder WithStateAndTeam(this SqlReportDataSourceBuilder source)
    {
        source.LeftJoin<ContactInfo, StateInfo>("dancingGoatState", contact => contact.ContactStateID, state => state.StateID);
        string name = source.Columns.Of<StateInfo>(state => state.StateName);
        string team = $"CASE WHEN {name} IN ('Pennsylvania', 'Ohio', 'Virginia') THEN '{UsaEast}' ELSE '{Other}' END";
        return source
            .Dimension<StateInfo>("State", "State", state => state.StateDisplayName)
            .LinksTo(StateFilter, name)
            .FilterBy(StateFilter, name)
            .Dimension("MarketingTeam", "Marketing team", team)
            .LinksTo(TeamFilter, team)
            .FilterBy(TeamFilter, team)
            .RowColumn<StateInfo>("DancingGoatState", "State", state => state.StateDisplayName)
            .RowColumn("DancingGoatTeam", "Marketing team", team);
    }
}
```

| Call | What marketers get |
|---|---|
| `Dimension` | **State** and **Marketing team** in **Group by** and **Split by** |
| `LinksTo` | Selecting a bar or slice filters the dashboard by it ([Link a dimension to a filter](sql-data-sources.md#link-a-dimension-to-a-filter)) |
| `FilterBy` | Tiles follow the **State** and **Marketing team** filters |
| `RowColumn` | Both columns in **Show records** ([Add columns to the records](#add-columns-to-the-records)) |

**Contacts** reads the contact already. **Activities** doesn't offer it, so its extender joins it first:

<!-- sample: MarketingTeams.cs#marketing-team-extenders -->
```csharp
/// <summary>Adds the state and the marketing team to Contacts tiles.</summary>
public sealed class ContactTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the fields, filters and record columns.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source.WithStateAndTeam();
}

/// <summary>Adds the state and the marketing team of an activity's contact to Activities tiles.</summary>
public sealed class ActivityTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Joins the contact, which Activities doesn't offer, then adds the fields, filters and record columns.</summary>
    /// <param name="source">The Activities data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .LeftJoin<ActivityInfo, ContactInfo>("dancingGoatContact", activity => activity.ActivityContactID, contact => contact.ContactID)
        .WithStateAndTeam();
}
```

Their registrations name the filters each extender applies:

<!-- sample: MarketingTeams.cs#marketing-team-registration -->
```csharp
[assembly: RegisterReportDataSourceExtender<ContactTeamExtender>("DancingGoat.ContactTeam", "XperienceReporting.Contacts",
    Filters = [MarketingTeams.StateFilter, MarketingTeams.TeamFilter])]
[assembly: RegisterReportDataSourceExtender<ActivityTeamExtender>("DancingGoat.ActivityTeam", "XperienceReporting.Activities",
    Filters = [MarketingTeams.StateFilter, MarketingTeams.TeamFilter])]
```

The two filters are written like [any other](filters.md):

<!-- sample: MarketingTeamFilters.cs#marketing-team-filter-registration -->
```csharp
[assembly: RegisterReportFilter<StateFilter>(MarketingTeams.StateFilter, "State")]
[assembly: RegisterReportFilter<MarketingTeamFilter>(MarketingTeams.TeamFilter, "Marketing team")]
```

<!-- sample: MarketingTeamFilters.cs#marketing-team-filters -->
```csharp
/// <summary>Narrows tiles to contacts of one or more states.</summary>
/// <param name="states">Reads the states.</param>
public sealed class StateFilter(IInfoProvider<StateInfo> states) : ReportFilter
{
    /// <summary>Gives one choice per state; the library adds "All". Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The choices by name; each value is the state's code name, which is the same in every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await states.Get()
                .OrderBy(nameof(StateInfo.StateDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(state => new ReportFilterOption(state.StateName, state.StateDisplayName))];
}

/// <summary>Narrows tiles to contacts of one or more marketing teams.</summary>
public sealed class MarketingTeamFilter : ReportFilter
{
    /// <summary>Gives one choice per team; the library adds "All".</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The teams.</returns>
    public override Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportFilterOption>>([new(MarketingTeams.UsaEast, MarketingTeams.UsaEast), new(MarketingTeams.Other, MarketingTeams.Other)]);
}
```

- A contact without a state is in **Other**, because `ELSE` takes it. Every contact is in exactly one team, so the teams add up to the total.
- The filter's values are code names, not IDs. IDs differ between environments, and a view or tile that stores one would then filter by another state.
- To keep the states of a team in the database instead of in code, join a table of your own that has one row per state, and use its column in place of the `CASE`.

A marketer now makes a view named **USA - PA, OH, VA Marketing Team Overview**, sets **Filter: Marketing team** to **Locked to chosen values** and chooses the team ([Filters in a view](dashboard-views.md#filters-in-a-view)). For states that are no team, lock **State** to several states. A lock isn't a permission: to keep a team from other teams' figures, override `GetAllowedValues` in the filter ([Limit what a person may see](filters.md#limit-what-a-person-may-see)).

## Add columns to the records

`RowColumn` adds a column to the data source's detail rows: in **Show records**, in **Rows** views, in the CSV export and in emails. It stands after the data source's own columns, and a **Rows** view can sort by it.

`RowColumn(identifier, displayName, sql, format, labels)` takes the SQL text of the value in one row; `RowColumn<TInfo>` takes a property. Leave `format` out for text and dates. Give another [format](custom-widgets.md#result-shapes-and-their-limits), such as `ReportFormat.Number`, for numbers. `labels` turns a stored value into the text shown.

- **Who sees it:** everyone who can see the data source's records, and for a data source with a **Rows** view, everyone who can see its rows. The permission stays the data source's own, so add nothing that needs a stricter one.
- **How many:** at most 5 for a data source, from all its extenders together. They come on top of the data source's own 10.
- **Identifiers:** start them with a name of your own. Two extenders with the same one stop the site at startup. One that the data source has too makes its rows and records fail, because its columns can depend on the tile's settings.
- **Only detail rows:** a data source without `Rows` or `RecordsOnly` can't get one. The site stops at startup.

## What you can read in the library's data sources

`Columns.Of<TInfo>` works with the Info classes a data source declares, with `From<TInfo>`, `Join`, `LeftJoin` or `Reads<TInfo>`. These are the ones in the library:

| Data source identifier | Info classes | Notes |
|---|---|---|
| `XperienceReporting.Contacts` | `ContactInfo`, `CountryInfo` | |
| `XperienceReporting.Activities` | `ActivityInfo`, `ActivityTypeInfo`, `ChannelInfo`, `BizFormInfo` | The form is matched only for form submissions, so its columns are NULL for other activities. |
| `XperienceReporting.ContentItems` | `ContentItemLanguageMetadataInfo`, `ContentItemInfo`, `DataClassInfo`, `ChannelInfo`, `ContentLanguageInfo`, `ContentWorkflowStepInfo`, `UserInfo` | A row is one item in one language. |
| `XperienceReporting.Orders` | `OrderInfo`, `OrderStatusInfo`, `CountryInfo`, `CustomerInfo` | `CountryInfo` is the country of the billing address. |
| `XperienceReporting.ProductsSold` | `OrderInfo`, `OrderStatusInfo`, `CountryInfo`, `OrderItemInfo` | A row is one item of an order, so a column of the order repeats for each of its items. |
| `XperienceReporting.Emails` | `EmailConfigurationInfo` | Only `EmailConfigurationID` and `EmailConfigurationPurpose` can be read. A row is one email sent to one recipient. |
| `XperienceReporting.Members` | `MemberInfo` | |
| `XperienceReporting.FormSubmissions` | None | Its rows have the alias `s`, with the columns `FormInserted`, `XperienceReportingForm` (the form's name) and `XperienceReportingFormCodeName`. Write them in SQL text, such as `s.FormInserted`. |

For another package's data source, or your own, use the classes its `Describe` declares.

To read a table that isn't listed, join it. With a typed join, such as `LeftJoin<ContactInfo, TInfo>(alias, fromColumn, column)` on **Contacts**, `Columns.Of<TInfo>` then works for the new class. Each class can be declared only once across the data source and all its extenders. To read a table again, or one without an Info class, use `Join(string)`.

## Add a filter

To make tiles follow a registered [filter](filters.md) that the data source doesn't read yet:

1. Name it in the registration's `Filters`, such as `Filters = [ReportingFilters.Channel]`.
2. Apply it: call `FilterBy` in the extender's `Describe`, with what the filter's values are compared with, or read `query.Context.Filters` in the extender's `Where` ([Filters › Read the selected values](filters.md#read-the-selected-values)).

A filter in `Filters` with neither `FilterBy` nor an overridden `Where` stops the site at startup. As with a data source, startup can't look inside `Where`: once you override it, make sure it handles every filter you named without a `FilterBy`.

Tiles of the data source then follow the filter, as they follow the data source's own. The data source's [`ReadsFilter`](filters.md#let-a-tile-leave-a-filter-out) isn't asked about a filter an extender added. A dimension your extender adds can also link to a filter the data source reads, with `LinksTo` right after it, or show on a map, with `OnMap`. You can't link or map the data source's own dimensions.

## Several extenders

A data source can have several extenders, from your site and from packages. They run by `Order`, lowest first, then by identifier, ignoring case. Their fields appear in that order, and an extender can use the joins of those that ran before it. One class can also be registered for several data sources, with a different identifier each time.

## Rules and limits

| Rule | What it means for you |
|---|---|
| Only SQL data sources can be extended. | Extending a row source, a data source that answers queries itself, or a widget stops the site at startup. |
| An extender only adds. | Calling `From`, `Rows`, `RecordsOnly`, `InWorkspace` or `InChannel` stops the site at startup, and so does a field identifier the data source or another extender already declared, ignoring case, a row column identifier of another extender, or a second time dimension. |
| Conditions are joined with `AND`. | They can only leave rows out. |
| A join must match at most one row for each row of the data source. | Otherwise counts and sums grow. For a one-to-many table, use `OUTER APPLY` with `TOP 1` or with an aggregate. `Join<TFrom, TInfo>` is an inner join, which also drops rows without a match; `LeftJoin` keeps them. |
| Aliases are shared by the whole query. | Start your join aliases with your own name, such as `dancingGoatEarlier`, so they don't clash with the data source's or another extender's. |
| Rows views select the data source's own columns by plain name. | A joined table with a column named like one of the data source's row columns makes its Rows view fail. In a derived table or `APPLY`, select only the columns you need, under names of your own. |
| An extender adds at most 5 [record columns](#add-columns-to-the-records) to a data source, together with its other extenders. | More stop the site at startup. |
| The data source's permission and `AllowAssistant` cover what you add. | Everyone who can see its tiles can see your fields, and where the data source allows it, [AIRA](aira-agent.md) can read them. Never add data that needs a stricter permission; write a separate data source for it. |
| A time dimension can be added to a data source that has none, such as **Content items**. | Its existing tiles then follow the date range. To add a date without changing them, declare it with `AdditionalDate`, which tiles follow only when they pick it. Prefer it over `TimeDimension` in an extender. |

Startup checks the registration and what `Describe` declares, not the SQL itself. A wrong column name or join fails when a tile loads ([Troubleshooting](troubleshooting.md#when-a-tile-fails)).

## Remove an extender

When you remove an extender, or one of its fields, tiles whose view uses the field ask to be configured. Its settings, conditions and filters are gone too, so other tiles of the data source show figures that are no longer narrowed by them.

### Related pages

- [SQL data sources](sql-data-sources.md)
- [Data source settings](data-source-settings.md)
- [Data sources that come with the library](built-in-data-sources.md)
- [Writing a data source](writing-a-data-source.md)
- [Filters](filters.md)
