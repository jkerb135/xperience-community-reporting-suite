---
title: Filters
parent: Developers
nav_order: 60
---

# Filters

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add a list of choices to the dashboard's **Filters** side panel, such as website channels or payment methods, that narrows every tile whose data source or widget reads it, unless the tile [has its own rule](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values). Write one filter class, register it once, and name it in each registration that should follow it. To let each dashboard decide instead, [offer a field as a filter](#offer-a-field-that-editors-add), without a filter class.

## Register a filter

<!-- sample: Filters.cs#payment-method-registration -->
```csharp
[assembly: RegisterReportFilter<PaymentMethodFilter>(PaymentMethodFilter.Identifier, "Payment method")]
```

`RegisterReportFilter<TFilter>(identifier, displayName)`:

- `identifier` is unique among filters, ignoring case. The one exception is a class derived from the filter already registered under it, which [replaces that filter](#replace-a-filter-of-the-library). Keep it in a constant on the filter class, as here, so registrations can name it.
- `displayName` is the label of the filter's choices in the Filters panel. It can be [translated](translating.md#translate-the-names-you-register).

The filter appears in a dashboard's Filters panel, opened by the round **Filter** button, when at least one of its tiles reads it without [ignoring it or having fixed values for it](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values), and an editor [added the filter to the dashboard](dashboards.md#choose-the-filters). A view that sets the filter shows it also on a dashboard that doesn't have it. A dashboard created in code names its filters in `DashboardDefinition.Filters`, and the values it opens with in `DashboardDefinition.FilterValues`. Without the filter, selecting a chart item can still set it, while the dashboard lets people [filter by any chart item](dashboards.md#filter-by-any-chart-item). The dashboard can [open with values of it](dashboards.md#values-the-dashboard-opens-with), and a view can [open with others, or lock it to them](dashboard-views.md#filters-in-a-view), with no code on your side. While a filter is in use, the [Applied filters bar](reading-a-dashboard.md#applied-filters) names it and its values.

### Filters that come with the library

| Filter | Constant | Value | Read by |
|---|---|---|---|
| Country | `ReportingFilters.Country` | The code name of a Kentico country (`CountryName`), such as `Germany` or `USA` | Contacts, Activities, Orders, Products sold |
| State | `ReportingFilters.State` | The code name of a Kentico state (`StateName`), such as `Ohio` | Contacts, Activities |
| Channel | `ReportingFilters.Channel` | The code name of a channel (`ChannelName`) | Activities, Emails |
| Form | `ReportingFilters.Form` | The code name of a Form Builder form | Form submissions, and Activities when the tile's activity type is Form submission |

All four filters use code names as values, so the values stored in views, tiles, dashboards and subscriptions mean the same country, state, channel or form on every environment. When your own data source applies **Country** or **Channel** with `FilterBy` or `LinksTo`, compare with the code name, such as `.FilterBy<CountryInfo>(ReportingFilters.Country, co => co.CountryName)` on a data source that joins `CountryInfo` (the `CMS_Country` table).

The **Form** filter offers every form to everyone who can see the filter, whatever workspace the form is in, because totals are the same for everyone who can see a dashboard. To limit who gets which forms, [derive from it](#limit-what-a-person-may-see).

The library's data sources also [offer other fields as filters](built-in-data-sources.md#filters-for-other-fields), such as **Order status**; you don't name those in a registration.

Name these in your own registrations, for example `Filters = [ReportingFilters.Country]`, instead of writing a country, state, channel or form filter of your own. To limit who sees which of their values, [derive from them](#limit-what-a-person-may-see). A dashboard then has one **Country** filter for all its tiles; two filters with the same label would show as two lists.

## Give the options

Derive from `ReportFilter` and return the options:

<!-- sample: Filters.cs#payment-method-filter -->
```csharp
/// <summary>A list of choices in the dashboard's Filters panel that narrows order tiles to one payment method.</summary>
/// <param name="paymentMethods">Reads the store's payment methods.</param>
public sealed class PaymentMethodFilter(IInfoProvider<PaymentMethodInfo> paymentMethods) : ReportFilter
{
    /// <summary>The filter's identifier, which data sources and widgets name in their <c>Filters</c>.</summary>
    public const string Identifier = "DancingGoat.PaymentMethod";

    /// <summary>Gives one choice per payment method; the library adds "All". Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The choices by display name; each value is the payment method's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await paymentMethods.Get()
                .OrderBy(nameof(PaymentMethodInfo.PaymentMethodDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(method => new ReportFilterOption(method.PaymentMethodID.ToString(CultureInfo.InvariantCulture), method.PaymentMethodDisplayName))];
}
```

- `ReportFilterOption(Value, Label)`: `Value` is what data sources receive and what the browser tab and email subscriptions remember; `Label` is what marketers see.
- Return the options in display order. The library adds **All** first; don't return an empty value.
- A person can choose one value or several. [What people see](#what-people-see) describes the list.
- The filter is created through dependency injection, scoped to the request, so it can read the database.

`GetOptions` runs whenever the dashboard page loads, and on every tile load where the reader chose a value of the filter, to check the values. It also runs to name the values a view or a tile sets, and to list the values in a tile's **Filter configuration**. Keep it fast. To limit which values a person may see, on every load, see [Limit what a person may see](#limit-what-a-person-may-see).

## What people see

The Filters panel and the subscription panel show each filter as a field to [choose several values from a list](reading-a-dashboard.md#choose-several-values-from-a-list). The [view panels](dashboard-views.md#filters-in-a-view) use the same field for the values a view opens with or locks.

- The chosen values show as tags in the field. While nothing is chosen, the Filters panel shows **All**, and the subscription panel "All, or what the dashboard or the reader's view opens with".
- People type to filter the list, however many choices there are.
- Data that matches **any** chosen value of a filter is shown. Different filters combine with AND: two countries and one channel give the data of either country that is also on that channel.
- Choosing nothing is the same as **All**: the filter narrows nothing.

Emails, the **Subscriptions** list and the header of a printed dashboard name every chosen value.

## Offer choices by who is asking

`GetOptions` gets a `ReportFilterContext`, which says who the choices are for: the signed-in user on a dashboard, or the recipient of a scheduled email. Don't read the signed-in user yourself; a scheduled email has none.

| Member | Returns |
|---|---|
| `int UserId` | It returns the person's user ID (`UserInfo.UserID`). |
| `Task<bool> CanView(ReportWorkspace workspace)` | It returns `true` when the person may view an application's data in the workspace. |

To offer only what the person may view, ask `CanView` for each workspace your choices come from and leave out those that answer `false`. A filter of your own that lists values from Content hub, for example, asks once for each workspace those values come from, with the application that owns the data and the workspace's ID, then offers the values of the workspaces that answered `true`.

The library's filters don't do this: their choices are the same for everyone.

A filter whose choices are the same for everyone ignores the context, as `PaymentMethodFilter` above does.

To name the values a [view](dashboard-views.md#filters-in-a-view) sets, the library calls `GetOptions` with a context whose `CanView` answers `true` for every workspace, because the view shows its values to all its people. `UserId` is still that person's. A value `GetOptions` doesn't return is named "(no longer available)".

A chosen value that isn't one of the person's choices is refused when a tile loads, even when the other chosen values are fine, unless the dashboard or the view they are on opens with it. The values of a view, those the dashboard opens with and a tile's fixed values aren't checked on load. In a scheduled email such a value is named "(no longer available)", and the tiles that read the filter show a message instead of figures. In the subscription panel it shows with "(no longer available)", so the person can take it out.

## Name the workspaces of values

Override `GetWorkspaces` when the data of your filter's values belongs to workspaces or channels. It is optional, and it decides nothing about who sees what. Editors are warned about people who see [totals of data they can't view](permissions.md#see-who-sees-totals-of-data-they-cant-view). This method tells that warning which of a tile's workspaces and channels are left where a view locks values, a tile has fixed values, or a developer limits a person.

| Member of `ReportFilter` | Returns |
|---|---|
| `Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken)` | It returns the choices. Your filter must override it. |
| `Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken)` | It returns the values a person may see. Null, the default, means no limit. |
| `Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken)` | It returns the workspaces and channels that the data of these values belongs to, with a channel as a `ReportChannel`. By default it returns none. |

- `values` are choices your filter gave. Some may no longer exist.
- When you name none, every workspace and channel the tile reads counts in the warning.
- Name only those of the values. They narrow the tile's workspaces of the same application; those of other applications stay.
- The **Form** filter names the workspaces of the chosen forms, and the **Channel** filter names the chosen channels. The **Country** filter names none.

## Limit what a person may see

Give one person only some of a filter's values, on every tile that reads the filter: the German team sees Germany, everyone else sees every country. Derive from the filter, override `GetAllowedValues`, and register your class under the same identifier. The example site does this to the library's **Country** filter:

<!-- sample: FilterLimits.cs#country-limit-registration -->
```csharp
[assembly: RegisterReportFilter<TeamCountryFilter>(ReportingFilters.Country, "Country")]
```

<!-- sample: FilterLimits.cs#country-limit -->
```csharp
/// <summary>The library's Country filter, with a limit: people in the German team see only Germany. It replaces the library's filter.</summary>
/// <param name="countries">Reads countries.</param>
/// <param name="roles">Reads the administration's roles.</param>
/// <param name="userRoles">Reads which users have a role.</param>
public sealed class TeamCountryFilter(IInfoProvider<CountryInfo> countries, IInfoProvider<RoleInfo> roles, IInfoProvider<UserRoleInfo> userRoles)
    : CountryFilter(countries)
{
    /// <summary>The code name of the role whose members see only Germany. The example site has no such role until you add one.</summary>
    private const string GermanTeam = "GermanTeam";

    /// <summary>Limits the members of the role to Germany. Reads the database.</summary>
    /// <param name="context">Whom the limit is for.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The code name of Germany for members of the role; null, no limit, for everyone else.</returns>
    public override async Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken)
    {
        var memberships = await userRoles.Get()
            .WhereEquals(nameof(UserRoleInfo.UserID), context.UserId)
            .WhereIn(nameof(UserRoleInfo.RoleID), roles.Get().WhereEquals(nameof(RoleInfo.RoleName), GermanTeam).Column(nameof(RoleInfo.RoleID)))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        return memberships.Any() ? ["Germany"] : null;
    }
}
```

| Member | Returns |
|---|---|
| `virtual Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken)` | It returns the filter's `Value`s that the person may see. `null`, the default, is no limit. An empty list hides the data. |

Limits are opt-in: a filter that doesn't override the method limits nobody, and the library's filters don't override it. Administrators aren't exempt: your code decides about them too.

### Replace a filter of the library

`CountryFilter`, `StateFilter`, `ChannelFilter` and `FormFilter`, in `XperienceCommunity.Reporting.BuiltIn`, are public classes to derive from. A class derived from the filter registered under the same identifier replaces it, whichever registration is read first, and its display name is the one people see. Its choices stay those of the base class unless you override `GetOptions` too, and `GetWorkspaces` of `FormFilter` and `ChannelFilter` is inherited. If your choices aren't forms' code names or channels' code names, override it as well. A filter of your own can override `GetAllowedValues` in the same way, without a second registration.

### Where the limit applies

The library calls `GetAllowedValues` on every load of a tile that reads the filter, for the person the load is for: the signed-in user on a dashboard, in an export and in [AIRA](aira-agent.md), or the recipient of a scheduled email.

- At **All**, `ReportContext.Filters` holds the allowed values, so whatever applies the filter keeps only that data.
- The limit applies also on a dashboard that [doesn't have the filter](dashboards.md#choose-the-filters).
- The Filters panel and the subscription panel offer only the filter's options that are also allowed. A chosen value that isn't is refused when a tile loads.
- Of the values a [view](dashboard-views.md#filters-in-a-view) locks or opens with, of those the [dashboard opens with](dashboards.md#values-the-dashboard-opens-with), and of a tile's fixed values, only the allowed ones remain.
- When none remains, or the person may see no value and the filter is at **All**, the tile says "None of this data is available to you." and the data source or widget isn't asked. A value the person had chosen before is refused instead, as any value that isn't one of their choices.
- Limited results are cached apart from unlimited ones, because the values are part of the cache key.

Return values as the filter's options write them: for **Country**, the country's code name, such as `Germany`. At **All** the library passes on what you return, sorted and each value once. It doesn't compare it with `GetOptions`, so a limit on **Form** should name only forms the person may view.

When `GetAllowedValues` throws, nobody gets unlimited data: the tile shows an error. The dashboard page and the subscription panel also call the method to list their choices, so while it throws for a filter they offer, they don't load. A scheduled email with a saved value for that filter isn't sent in that run and stays due.

The method runs on every load, also when the result is cached, and again to list choices. Keep it fast.

### What a limit doesn't reach

A limit narrows only the data that a filter narrows. It isn't a permission on the data itself.

- A tile whose data source or widget doesn't name the filter in `Filters` shows everything. In the example, the German team still sees every country's **Members**.
- So does a tile whose [`ReadsFilter`](#let-a-tile-leave-a-filter-out) returns `false` for the filter.
- A row source with no `FilterBy` for it, a data source that overrides `Where` without applying it, or a widget that doesn't read the values isn't narrowed either ([Apply the filter](#apply-the-filter)).

A data source with sensitive rows must name the filter in its registration and apply it, or require a [permission](developer-permissions.md#require-a-permission).

A tile doesn't tell people that they see limited data, so two people can see different numbers in the same tile.

The [local MCP server](mcp-server.md) checks tiles without a user, so without limits. It reports each tile's state and the size of its answer, never the data.

## Upgrade a custom filter

`GetOptions` now takes the context first. A filter written for an earlier prerelease no longer compiles until you add the `ReportFilterContext context` parameter, before `CancellationToken cancellationToken`. A filter that doesn't depend on the person needs no other change.

`new ReportFilterContext(...)` now takes the user ID first: `ReportFilterContext(int userId, Func<ReportWorkspace, Task<bool>> canView)`. You construct it only in your own tests, so only those need the change.

## Offer a field that editors add

A dimension can offer itself as a filter that editors add to the dashboards that want it, with [**Manage filters**](dashboards.md#choose-the-filters) in edit mode. For example, `.Dimension("Team", "Team", "t.TeamName").OffersFilter("Acme.Team", "t.TeamCode")`. The [contact city sample](extending-data-sources.md#offer-a-filter-that-editors-add-contact-city) is a complete one.

An editor who has a tile of the data source finds the filter there. You write no `ReportFilter` class, call no `FilterBy`, and name nothing in the registration's `Filters`: the library reads the choices from the data and narrows the queries itself.

| Call, right after a `Dimension` | Where |
|---|---|
| `OffersFilter(filter, valueSql, displayName)` | Use it in an SQL data source or an extender. `valueSql` is a column or expression. |
| `OffersFilter<TInfo>(filter, column, displayName)` | Use it in the same places with a property of an Info class, such as `c => c.ContactCity`. |
| `OffersFilter(filter, filterValue, displayName)` | Use it in a row source. `filterValue` reads the value from a row. |

- `filter` is the filter's identifier: a code name of your own, not that of a registered filter. Data sources that offer the same identifier share one filter. The same name with different identifiers gives two filters.
- The value is what queries compare, such as a code name. The dimension's own value is the label. "(none)" stands for rows whose value is NULL or empty.
- `displayName` is optional and defaults to the dimension's name. It can be a [`{$key$}` text](translating.md#translate-the-names-you-register). When several data sources offer the filter, one of their names is used.
- A dimension takes one of `LinksTo` and `OffersFilter`, not both. An offered filter is selectable in charts without `LinksTo`.
- A plain `ReportDataSource`, which answers queries itself, can't offer a filter: write a filter class. In a [custom widget's](custom-widgets.md#shape-rows-with-reportdata) `ReportData`, such a dimension is a plain one.
- Everyone who can open the dashboard can read the choices, so don't offer names of people.

| Use a registered `ReportFilter` with `LinksTo` and `FilterBy` when | Use `OffersFilter` when |
|---|---|
| The choices come from somewhere else than the data. | The choices are the values in the data. |
| You must limit who sees what, with [`GetAllowedValues`](#limit-what-a-person-may-see). | No one needs a limit of their own. |

The library's data sources offer these ([Data sources that come with the library](built-in-data-sources.md#filters-for-other-fields)), with constants in `ReportingFilters`: `ActivityType`, `Page`, `ReferringSite`, `VisitedSite`, `ContactStatus`, `OrderStatus`, `PaymentMethod`, `ShippingMethod`, `EmailPurpose`, `MemberStatus`, `MemberSignIn`, `ContentStatus`, `ContentType`, `WorkflowStep` and `ContentLanguage`.

A field that an extender offers as a filter on the **Activities** data source is also a field of the site's [test traffic rule](test-traffic.md#fields-and-comparisons).

## Use it in a data source or widget

Name the filter in the registration's `Filters`, as the **Orders** registration does:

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

A filter named in `Filters` must be registered: a missing one stops the site at startup with "the filter '...' is not registered" ([Troubleshooting › Startup errors](troubleshooting.md#startup-errors)).

A tile whose data source or widget doesn't read a filter ignores it, and says so in its top right corner: "1 filter not applied", with "Not filtered by Payment method" in the list behind it ([Reading a dashboard › Not filtered by](reading-a-dashboard.md#not-filtered-by)). Editors can also set a single tile to ignore a declared filter or to use fixed values of it, with no code on your side ([in the properties panel](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values), or with [`TileDefinition.Filters`](provisioning-dashboards.md#define-and-create-a-dashboard) in code).

A filter can also be set from a chart: an SQL data source or a row source links a dimension to it ([SQL data sources › Link a dimension to a filter](sql-data-sources.md#link-a-dimension-to-a-filter)), and a custom widget links the items of its result ([Custom widgets › Link chart items to a filter](custom-widgets.md#link-chart-items-to-a-filter)).

## Apply the filter

How the chosen values narrow the data depends on the kind of component:

| Component | What to do |
|---|---|
| SQL data source, values compared with one column or expression | Describe it with `FilterBy`. The library writes the condition for one value or several. |
| SQL data source, a condition `FilterBy` can't express, such as a nested query | Override `Where` and read [the selected values](#read-the-selected-values). |
| [Row source](writing-a-data-source.md#write-a-row-source) | Describe it with `FilterBy`, from a value of the row or with your own rule. The library leaves out the other rows. |
| Any other data source, or a custom widget | Read [the selected values](#read-the-selected-values) and keep the data that matches any of them. |

The **Orders** data source applies the payment method filter with one line of `Describe`, `.FilterBy<OrderInfo>(PaymentMethodFilter.Identifier, o => o.OrderPaymentMethodID)`:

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

On an SQL data source, `FilterBy` has two forms, both on `SqlReportDataSourceBuilder` ([SQL data sources › Narrow by a filter](sql-data-sources.md#narrow-by-a-filter)):

| Method | What the values are compared with |
|---|---|
| `FilterBy<TInfo>(filter, column)` | The values are compared with a property of an Info class that you declared with `From`, `Join` or `LeftJoin`, such as `co => co.CountryName`. |
| `FilterBy(filter, sql)` | The values are compared with a column or SQL expression, such as `"co.CountryName"`. |

The filter's `Value`s must be what the column or expression holds. Startup refuses a `FilterBy` whose filter isn't in the registration's `Filters`, and an SQL data source that registers a filter but has neither a `FilterBy` for it nor its own `Where` ([Troubleshooting › Description problems](troubleshooting.md#description-problems)).

The second check has a limit. Once a data source overrides `Where`, even only for its settings, the library can't tell whether the code applies a filter, so it checks none of them. Give each filter a `FilterBy` or handle it in `Where`; otherwise its tiles look filtered and show everything.

### Filter a row source

`RowReportDataSourceBuilder<TRow>` has two forms of `FilterBy` as well ([Writing a data source › Filter rows your own way](writing-a-data-source.md#filter-rows-your-own-way)):

| Method | What it keeps |
|---|---|
| `FilterBy(filter, value)` | It keeps the rows whose value, as text, equals one of the chosen values, ignoring case. A row where it is null is left out while the filter has a value. |
| `FilterBy(filter, matches)` | It keeps the rows that your rule matches with the chosen values, for example a row with several tags. |

Startup refuses a `FilterBy` whose filter isn't in the registration's `Filters`. It can't tell whether a row source whose registration names a filter applies it, because `Load` may do it, so a filter with no `FilterBy` starts fine. Give each filter a `FilterBy` or handle it in `Load`; otherwise its tiles look filtered and show everything.

## Let a tile leave a filter out

A data source with settings can declare a filter that only some of its tiles can follow. Override `ReportDataSource<TSettings>.ReadsFilter`, which `SqlReportDataSource<TSettings>` and `RowReportDataSource<TRow, TSettings>` inherit:

| Member | Returns |
|---|---|
| `virtual bool ReadsFilter(string filterIdentifier, TSettings settings)` | It returns whether a tile with these settings reads the declared filter. The default is `true`. |

The **Activities** data source declares **Form**, but only form submissions belong to a form. Its override returns `filterIdentifier != ReportingFilters.Form || string.Equals(settings.ActivityType, PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase)`.

When a tile doesn't read a filter, the following applies:

- The value isn't in `ReportContext.Filters`.
- The value isn't part of the tile's cache key.
- The tile says "Not filtered by" and the filter's name while the filter is set.
- The filter isn't offered on a dashboard where no tile reads it.
- A tile's rule to ignore the filter or fix its values has no effect.

Custom widgets read every filter their registration names.

## Read the selected values

The values arrive in `ReportContext.Filters`, an `IReadOnlyDictionary<string, IReadOnlyList<string>>` keyed by the filter's identifier, ignoring case. You need it only for what `FilterBy` can't do. Read the list with `TryGetValue(identifier, out var values)`, and keep data that matches any of the values, for example with `WhereIn`.

The example site's **Coffee sampler funnel** widget (`Reporting/Examples/CoffeeSamplerFunnelWidget.cs`) does this for **Country**: an activity has no country, so its queries keep the activities whose contact is in one of the chosen countries, with a nested query on the contacts and another on the countries, which finds the IDs of the chosen code names.

What you can rely on:

| Case | `Filters` |
|---|---|
| The filter is at **All** | It has no entry for the filter, unless the person is [limited](#limit-what-a-person-may-see). |
| The [view](dashboard-views.md#filters-in-a-view) locks the filter, or the view or [dashboard](dashboards.md#values-the-dashboard-opens-with) opens with values and the reader chose none | It has the view's or dashboard's values, less those a limit doesn't allow. The list is empty only when the limit allows none of them, and then your code isn't asked. They aren't checked against `GetOptions`, so a value can be one that no longer exists. |
| The filter is at **All** and the person is limited | It has a list of at least one value, which is what `GetAllowedValues` returned, each once, in ordinal order. |
| The reader selects one or more values | It has a list of at least one value, each once, in ordinal order. Each is one of the values `GetOptions` gave for that person, or one the view or the dashboard opens with, and allowed for them. The library refuses any other value before your code runs, and the tile shows "A filter value is not one of the filter's options." |
| A filter you didn't name in `Filters` | It never has an entry, even when the filter is selected on the dashboard. |
| A filter `ReadsFilter` returns `false` for | It has no entry for the filter. |
| A filter the tile [ignores](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) | It is the same as for **All**, so it has no entry, or the allowed values of a limited person. A view's lock still applies. |
| A filter the tile has fixed values for | It has the tile's values, less those a limit doesn't allow, and under a view's lock only those in both. When none remains, your code isn't asked. They aren't checked against `GetOptions`. |
| A filter that isn't on the [dashboard's list](dashboards.md#choose-the-filters), while **Filter by any chart item** is off | Whatever value is sent, it is the same as for **All**, so it has no entry, or the allowed values of a limited person. A view's lock still applies. |

Pass the values through the `Where…` methods or your API's parameters, never as part of a query text you build, and parse numbers with the invariant culture.

### Upgrade code that reads a filter

`ReportContext.Filters` was `IReadOnlyDictionary<string, string>` and is now `IReadOnlyDictionary<string, IReadOnlyList<string>>`. This is a breaking change for custom widgets and data sources that read it: code that takes one `string` no longer compiles.

| Before | Now |
|---|---|
| `TryGetValue(identifier, out string? method)` | `TryGetValue(identifier, out var methods)` |
| `WhereEquals(column, int.Parse(method, CultureInfo.InvariantCulture))` | `WhereIn(column, methods.Select(method => int.Parse(method, CultureInfo.InvariantCulture)).ToList())` |
| `new Dictionary<string, string>()` in a test | `new Dictionary<string, IReadOnlyList<string>>()` |

In an SQL data source, you can usually replace the filter's condition in `Where` with `FilterBy`, and delete the override if nothing else is left in it. Email subscriptions saved with one value per filter keep working; you don't need to change them.

Cached results are kept per set of chosen values, for the filters the registration reads ([Caching and limits](caching-and-limits.md)).

### Related pages

- [Report context](report-context.md)
- [Permissions in code](developer-permissions.md)
- [SQL data sources](sql-data-sources.md)
- [Reading a dashboard › Filter the whole dashboard](reading-a-dashboard.md#filter-the-whole-dashboard)
