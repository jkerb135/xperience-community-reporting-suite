---
title: Provisioning dashboards
parent: Developers
nav_order: 75
---

# Provisioning dashboards

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Create dashboards in code when marketers shouldn't start from an empty list: default dashboards for a client's site, dashboards over sample data, or a migration from another reporting tool. To get the code of a dashboard that exists, ask a coding agent for it ([Building dashboards with a coding agent](mcp-server.md#take-the-dashboard-to-other-sites)). To move dashboards somebody built in the admin between environments, use continuous integration instead ([Deployment](deployment.md)).

There are two ways. Call `DashboardProvisioner.Ensure` yourself, described first, or register a [system dashboard](#system-dashboards), which the library creates for you and nobody can delete in the admin.

## Define and create a dashboard

A dashboard created in code may use any data source, also an optional one that isn't [switched on](getting-started.md#switch-on-the-optional-data-sources).

`AddXperienceReporting` registers `DashboardProvisioner` for each request scope. Take it in a constructor, or resolve it from a scope you create, and pass `Ensure` the whole dashboard:

<!-- sample: ProvisioningDashboards.cs#store-dashboard -->
```csharp
/// <summary>Creates the dashboard the store team starts with.</summary>
/// <param name="provisioner">Creates dashboards in code.</param>
public sealed class StoreDashboard(DashboardProvisioner provisioner)
{
    /// <summary>Creates the Store dashboard, unless it exists. Writes to the database.</summary>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>The dashboard's ID and whether it was created now.</returns>
    public Task<DashboardProvisionResult> Create(CancellationToken cancellationToken) =>
        provisioner.Ensure(
            new DashboardDefinition("DancingGoat.Store", "Store",
            [
                // Data source tiles: a view, and optionally the data source's settings.
                new("DancingGoat.Orders", "Revenue", 0, 0, 4, 3) { View = ReportView.Number("Revenue", compare: true) },
                new("DancingGoat.Orders", "Large orders by status", 4, 0, 8, 3)
                {
                    View = ReportView.Line("Orders", splitBy: "Status", ReportGrain.Week),
                    Properties = new OrdersSettings { OnlyLargeOrders = true, MinimumTotal = 100 },
                },

                // A custom widget tile: no view, optionally the widget's properties.
                new("DancingGoat.CartsAndOrders", "Carts and orders", 0, 3, 6, 4)
                {
                    Description = "This tile counts the carts changed in this period, including ones that became orders.",
                    Properties = new CartsAndOrdersProperties { Donut = true },
                },
            ])
            {
                DefaultRangeDays = 90,

                // What people can choose in the Filters panel; without it, only selecting a chart item filters.
                Filters = [PaymentMethodFilter.Identifier],
            },
            cancellationToken);
}
```

A text tile is placed like a custom widget tile: use the component identifier `XperienceReporting.Text`, and set `Properties` to a `TextTileProperties` (namespace `XperienceCommunity.Reporting.BuiltIn`) with its `Text`.

The library creates its tables when the application starts, so call `Ensure` after that, for example from a command of your own admin page. It checks no user's permissions; protect the code that calls it.

`DashboardDefinition`:

| Member | Default | Meaning |
|---|---|---|
| `CodeName` | | It identifies the dashboard. It must be a valid code name of at most 200 characters, unique among dashboards. |
| `DisplayName` | | It is the name in the **Dashboards** application and has at most 200 characters. |
| `Tiles` | | These are the tiles, in any order. The list may be empty. |
| `DefaultRangeDays` | 30 | It is the date range the dashboard opens with, which is 7, 30 or 90 days. |
| `Workspace` | null | It is the code name of the workspace the dashboard belongs to ([Permissions › Keep a dashboard to one workspace](permissions.md#keep-a-dashboard-to-one-workspace)). Null or empty shares it with everyone who can open Dashboards. |
| `Filters` | empty | These are the identifiers of the [filters](dashboards.md#choose-the-filters) people can choose on the dashboard, in the order the panel offers them, such as `Filters = [ReportingFilters.Country, ReportingFilters.OrderStatus]`. Each is a registered filter, or one a data source offers with `OffersFilter`. One that no tile reads is shown once a tile does. |
| `FilterValues` | empty | These are the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with), by the identifier of a filter that is in `Filters`, such as `FilterValues = new Dictionary<string, IReadOnlyList<string>> { [ReportingFilters.OrderStatus] = ["Pending"] }`. Use the values as the filter stores them, which can differ from the names people see. They aren't checked against the filter's choices, and a value that doesn't exist matches nothing. A filter without values opens at **All**. |
| `FilterByAnyItem` | true | It says whether selecting a chart item filters the other tiles also by a filter that isn't in `Filters` ([Filter by any chart item](dashboards.md#filter-by-any-chart-item)). |
| `IsRestricted` | false | It says whether only administrators see the new dashboard, until someone chooses roles and users on its **General** page. False shows it, with all its totals, to everyone who can open it ([Who can see this](dashboard-views.md#who-can-see-this)). |

`TileDefinition`:

| Member | Default | Meaning |
|---|---|---|
| `ComponentIdentifier` | | It is the identifier that the data source or custom widget is registered under. |
| `Title` | | It is the tile's title and has at most 200 characters. |
| `Description` | null | It is plain text under the title, at most 200 characters, for what the title can't say, such as what counts and what doesn't. |
| `X`, `Y` | | These are the column and row of the top left corner, counted from 0. The grid has 12 columns. |
| `Width`, `Height` | | These are the size in columns and rows, at least the registration's `MinWidth` and `MinHeight`, at most 12 columns and 24 rows. |
| `View` | null | It says how a data source tile shows its data. Without one, the tile says "Configure this tile" until a marketer picks a view. Leave it null for a custom widget. |
| `Properties` | null | It is an instance of the data source's [settings class](data-source-settings.md) or the [widget's properties class](custom-widgets.md). Null uses the class's defaults. |
| `ExtenderProperties` | empty | These are the settings of the data source's [extenders](extending-data-sources.md#add-settings), with at most one instance of each of their settings classes. An extender without one here uses its defaults. |
| `Filters` | empty | It says what the tile does with [dashboard filters](filters.md) instead of following them. It is an `IReadOnlyDictionary<string, TileFilter>` keyed by filter identifier. |

A `TileFilter` is `TileFilter.Ignored`, which shows all data, or `TileFilter.Fixed(params string[] values)`, which always uses those values. For example, `Filters = new Dictionary<string, TileFilter> { [ReportingFilters.Country] = TileFilter.Ignored }` keeps a total beside filtered tiles. Fixed values are the `Value`s of the filter's options; `Ensure` doesn't check that they exist. The library's **Country**, **State**, **Channel** and **Form** filters use code names, such as `TileFilter.Fixed("Germany")`, which are the same on every environment. A filter of your own may use IDs, which differ between databases. A view's lock and a person's limit still apply ([what the tile then shows](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values)).

Settings hold what the form control stores, not what it shows. A drop-down stores the option's value: if your options provider gives form IDs, look the ID up and set that.

`Properties` holds only the data source's own settings. Those an extender added go in `ExtenderProperties`, a list, such as `ExtenderProperties = [new ReturningCustomersSettings { CustomerType = ReturningCustomersSettings.First }]` on an `XperienceReporting.Orders` tile of the example site.

`Ensure` checks the types of `Properties` and `ExtenderProperties`, not the validation rules on the classes. A tile whose settings break a rule, such as a required field left empty, is created and says "Configure this tile".

## Views

`ReportView` has a method for each [view](views.md). Name measures and fields by the **identifiers** the data source declares in `Describe` ([Writing a data source › Describe the fields](writing-a-data-source.md#describe-the-fields)), not by their display names.

| Method | Defaults |
|---|---|
| `Number(measure, compare)` | `compare`: false. True compares with the previous period. |
| `Number(measure, compareWith, target)` | `target`: null |
| `Line(measures, grain)` | `grain`: `ReportGrain.Day` |
| `Line(measure, splitBy, grain)` | `grain`: `ReportGrain.Day` |
| `Bar(groupBy, measure, topN, other, grain, splitBy, arrangement)` | `topN`: 10, `other`: false, `grain`: `ReportGrain.Day`, `splitBy`: null, `arrangement`: `ReportArrangement.Clustered` |
| `Column(groupBy, measure, topN, other, grain, splitBy, arrangement)` | `topN`: 10, `other`: false, `grain`: `ReportGrain.Day`, `splitBy`: null, `arrangement`: `ReportArrangement.Clustered` |
| `Donut(groupBy, measure, topN, other, grain)` | `topN`: 10, `other`: false, `grain`: `ReportGrain.Day` |
| `Map(groupBy, measure)` | It has no defaults. `groupBy` is a dimension that the data source shows on a map. |
| `Table(groupBy, measures, sortBy, sortDescending, topN, grain)` | `sortBy`: the first measure, `sortDescending`: true, `topN`: 10, `grain`: `ReportGrain.Day` |
| `Rows(sortBy, sortDescending, topN)` | `sortBy`: the data source's own order, `sortDescending`: true, `topN`: 50 |

`compareWith` is a `ReportComparison`: `None`, `PreviousPeriod`, `LastYear` or `Target`, as in the tile's [**Compare with**](views.md#number) field. `ReportView.Number("Revenue", ReportComparison.LastYear)` compares with last year, and `ReportView.Number("Revenue", ReportComparison.Target, target: 3000)` with a target, per month for a measure that adds up. The target has the measure's own unit, so 0.25M is 25%, and a duration is in seconds. `Number` throws `ArgumentOutOfRangeException` for `Target` without a target greater than 0, and for a value that isn't a comparison.

`splitBy` names a dimension other than `groupBy` and [splits every bar or column into parts](views.md#split-bars-and-columns). `arrangement` is `ReportArrangement.Clustered` (side by side), `ReportArrangement.Stacked` or `ReportArrangement.Stacked100` (stacked to 100%), and is ignored without `splitBy`. Only a measure that adds up can be stacked, either way.

In a Bar, Column, Donut or Table, `grain` applies only when it is grouped by the date the view follows. A Bar or Column grouped by that date ignores `topN` and `other` and shows [every period, at most 50](views.md#bars-and-columns-by-date). With the default `ReportGrain.Day`, a range longer than 50 days shows a message, so set `grain` for a longer range.

A view follows the data source's time dimension. Two methods on a view change that, and each returns a new view:

| Method | The view follows |
|---|---|
| `ByDate(date)` | It follows a date that the data source declares with `AdditionalDate`, such as `ReportView.Number("NewContacts").ByDate("Changed")`. To group by date, name the same identifier, such as `ReportView.Bar("Changed", "NewContacts").ByDate("Changed")`. |
| `ForAllDates()` | It follows no date, as in `ReportView.Number("NewContacts").ForAllDates()`. Only an SQL data source, or one without a time dimension, offers it. |

`Changed` is the **Last change** date that the example site's [extender](extending-data-sources.md#add-a-column-and-a-condition-to-contacts) adds to **Contacts**.

The row columns a Rows view can sort by come from the data source when the tile loads, so `Ensure` doesn't check `sortBy` there. A column that doesn't exist leaves the rows in the data source's order.

## When the dashboard already exists

`Ensure` returns a `DashboardProvisionResult` with the `DashboardId` and whether the dashboard was `Created`. When a dashboard already has the code name, ignoring case, nothing is written and `Created` is false: a marketer may have changed the dashboard since. This makes it safe to call on every deployment, and it has these consequences:

- A definition you change in code doesn't change dashboards that exist. To get the new version, delete the dashboard in the admin or use a new code name. A [system dashboard](#system-dashboards) can't be deleted, so it has **Reset to original** instead.
- The next call creates a dashboard again after somebody deleted it.
- `Ensure` doesn't report mistakes in the rest of the definition while the dashboard exists.

When two application instances call `Ensure` for the same new dashboard at the same moment, one creates it and the other fails on the unique code name; its next call finds the dashboard.

## Errors

`Ensure` checks the whole definition first, by the rules the dashboard editor uses. A mistake throws `ArgumentException` and nothing is written. The message names the dashboard, and the tile by its title. `Ensure` refuses the following mistakes.

- The code name isn't valid, or the display name or a title is empty or too long.
- The default range is other than 7, 30 or 90 days.
- The workspace doesn't exist on the site.
- A data source or custom widget isn't registered.
- An entry in the dashboard's `Filters` is neither a registered filter nor offered by any data source.
- The data source can't show a view, for example because of an unknown measure, a date it doesn't offer, a Line of measures with different formats, a Line or a grouping by date without a date to follow, a comparison over all dates, or Rows without detail rows. A view on a custom widget is refused too.
- A Bar or Column is split by something other than a dimension, or by the field it groups by. It is also refused when it is stacked, also to 100%, with an average, rate or unique count.
- `Properties` has a type other than the component's own class.
- An instance in `ExtenderProperties` isn't of a settings class of one of the data source's extenders, or it is a second instance of one class.
- A rule in a tile's `Filters` names a filter that the data source or widget neither declares nor offers. The dashboard doesn't need to have the filter. `TileFilter.Fixed` without values is refused too.
- Tiles overlap, lie outside the grid or are smaller than the component allows.

A data source or widget made for the other Customer Data Platform mode is allowed. Its tile says "Not available with this site's marketing setup", as it does after a site switches modes ([Customer Data Platform in code](developer-customer-data-platform.md)).

## System dashboards

A system dashboard comes with a site's or a package's code. The library creates it when the site starts, and people can't delete it in the admin. Write a class that derives from `SystemDashboard` and returns a `DashboardDefinition` from `Define`:

<!-- sample: SystemDashboardSample.cs#system-dashboard -->
```csharp
/// <summary>Defines the overview dashboard that comes with Acme's code.</summary>
/// <param name="configuration">The site's configuration, which sets the default range.</param>
public sealed class AcmeOverview(IConfiguration configuration) : SystemDashboard
{
    /// <summary>Defines the dashboard: new contacts and the form submissions of each form.</summary>
    /// <returns>The dashboard, with the code name the class is registered under.</returns>
    public override DashboardDefinition Define() =>
        new("Acme.Overview", "Acme overview",
        [
            new("XperienceReporting.Contacts", "New contacts", 0, 0, 4, 4) { View = ReportView.Number("NewContacts", compare: true) },
            new("XperienceReporting.FormSubmissions", "Submissions by form", 4, 0, 8, 4) { View = ReportView.Bar("Form", "Submissions") },
        ])
        {
            // 7, 30 or 90 days.
            DefaultRangeDays = configuration.GetValue("Acme:DefaultRangeDays", 90),
            Filters = [ReportingFilters.Country, ReportingFilters.Form],
            IsRestricted = true,
        };
}
```

Register it with this line, in a file of the project that holds the class, above any namespace (the attribute and `SystemDashboard` are in the `XperienceCommunity.Reporting` namespace): `[assembly: RegisterSystemDashboard<AcmeOverview>("Acme.Overview")]`

The assembly must be [marked `AssemblyDiscoverable`](getting-started.md#mark-the-assembly-with-your-data-sources), as for data sources. The code name in the attribute and the one in the definition must be the same, ignoring case. The class is created through dependency injection with a scoped lifetime, so its constructor can take services. You don't register it yourself; `AddXperienceReporting` does. `Define` runs when the site starts, without a signed-in user, and again when someone resets the dashboard, so don't make it depend on who is signed in. The definition takes the same [members](#define-and-create-a-dashboard) as for `Ensure`.

### What the library does with it

- **At every start**, after it has installed its tables, the library creates each registered dashboard that is missing. One that exists is left as it is, so a changed definition arrives only when someone selects [**Reset to original**](dashboards.md#reset-a-dashboard-to-the-original).
- A dashboard that already has the code name, such as one you created with `Ensure` before, becomes the system dashboard. Its content doesn't change until someone resets it.
- In the list, the **Type** column says **System**, and **Delete** is disabled. The server refuses the delete too.
- People can still edit it, move it, choose who sees it, make views and [clone](dashboards.md#clone-a-dashboard) it. A clone is an ordinary dashboard.
- Deleting it in code, or with a [continuous integration restore](deployment.md), isn't blocked. The next start creates it again.
- Nothing about being a system dashboard is stored in the database. Once the registration is gone, for example because the package was uninstalled, the dashboard stays and is an ordinary one that can be deleted.

### What a reset puts back

A reset puts back the name, default range and tiles of the definition. Changes people made to them are lost.

| Stays as people left it | Details |
|---|---|
| Workspace | The workspace stays also when the definition names another one. |
| Who can see it | `IsRestricted` applies only when the dashboard is created. |
| Email subscriptions | They are not part of the definition. |
| Filters people added | They stay, besides those in the definition's `Filters`. |
| Values the dashboard opens with | The values in the definition's `FilterValues` replace those of the same filters. For a filter that isn't in `FilterValues`, the values people chose stay. |
| Filter by any chart item | `FilterByAnyItem` applies only when the dashboard is created. |
| Views | A tile with the same data source and title keeps its place in views. Views lose the tiles that no longer exist. |

Because the title identifies a tile, renaming a tile in your definition takes it out of the views that showed it when someone resets.

### When to use it instead of Ensure

| | `Ensure` | System dashboard |
|---|---|---|
| Who creates it | Your code creates it when you call it. | The library creates it at every start. |
| Can people delete it in the admin | Yes | No |
| Getting a changed definition | Delete the dashboard and call `Ensure` again, or use a new code name. | Someone selects **Reset to original**. |

Use a system dashboard when every installation should have it, such as a dashboard that ships with a package. Use `Ensure` for a starting point that people may throw away, sample data, or a one-time migration, and when your code decides at run time which dashboards to create.

### Errors at startup

The site doesn't start when a registration has an invalid code name, names an abstract class, or repeats a code name ([Troubleshooting › Registration problems](troubleshooting.md#registration-problems)). A definition that can't be stored, by the [rules above](#errors), or that has another code name than the registration, is logged as an error naming the class (event `SYSTEM_DASHBOARD`). The site and the other dashboards start normally, and the next start tries again.

### Related pages

- [Writing a data source](writing-a-data-source.md)
- [Data source settings](data-source-settings.md)
- [Custom widgets](custom-widgets.md)
- [Dashboards › Reset a dashboard to the original](dashboards.md#reset-a-dashboard-to-the-original)
- [Deployment](deployment.md)
- [Building dashboards with a coding agent](mcp-server.md)
- [Example site › Sample dashboards](example-site.md#sample-dashboards)
