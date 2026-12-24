---
title: Troubleshooting
parent: Developers
nav_order: 130
---

# Troubleshooting

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Find what a startup error or a failing tile means and how to fix it. The library checks registrations when the site starts, so most mistakes stop the site with one message that lists all of them, instead of surfacing later on a marketer's tile.

## Startup errors

An invalid registration makes `AddXperienceReporting` throw `InvalidOperationException`, and the site doesn't start. The message lists every problem, one per line:

```text
Report data source, extender, widget, filter and system dashboard registrations are not valid:
- DancingGoat.Orders: the filter 'DancingGoat.Region' is not registered.
- DancingGoat.Orders: the measure 'Count' needs a format other than text.
```

Each line starts with the identifier of the registration it's about. Filters are checked first, then data sources and widgets, and system dashboards last; a registration with a problem isn't described, so fix the registration problems first and its description problems show up on the next start.

To see these errors in a test run instead, see [Testing](testing.md).

### Registration problems

| Message | Fix |
|---|---|
| `'Acme Orders' (Namespace.Type): the data source identifier is not a valid code name.` (or `widget`, `filter`) | Use letters, digits, `.`, `_` and `-` only, as in `Acme.Orders`. |
| `{identifier}: the data source display name is empty.` (or `widget`, `filter`) | Pass a display name. |
| `{identifier}: Namespace.Type is not a concrete data source class.` (or `widget`, `filter`) | Register a non-abstract class that derives from `ReportDataSource`, `ReportDataSource<TSettings>`, `SqlReportDataSource`, `SqlReportDataSource<TSettings>`, `RowReportDataSource<TRow>` or `RowReportDataSource<TRow, TSettings>`; for a widget, `ReportWidget` or `ReportWidget<TProperties>`; for a filter, `ReportFilter`. |
| `{identifier}: the identifier is registered more than once.` | Data sources and widgets share one set of identifiers, ignoring case. Rename one. |
| `{identifier}: the filter identifier is registered more than once.` | Rename one of the filters. To replace one, such as a filter of the library, derive your class from it ([Filters › Replace a filter of the library](filters.md#replace-a-filter-of-the-library)). |
| `Namespace.Type: The dashboard code name '{codeName}' is not a valid code name of at most 200 characters.` | Give `RegisterSystemDashboard` a valid code name. |
| `{codeName}: Namespace.Type is not a concrete system dashboard class.` | Register a non-abstract class that derives from `SystemDashboard`. |
| `{codeName}: the system dashboard is registered more than once.` | Register each code name once, ignoring case. |
| `{identifier}: the permission is empty.` | Remove `Permission` to use the default, or set a permission name ([Permissions in code](developer-permissions.md)). |
| `{identifier}: CacheMinutes is negative; use 0 to turn caching off.` | Use 0 or more. |
| `{identifier}: Availability is not a defined value.` | Use a `ReportAvailability` member. |
| `{identifier}: the filter '{filter}' is not registered.` | Register the filter with `RegisterReportFilter`, in a discoverable assembly, or fix the identifier in `Filters`. |
| `{identifier}: it is registered as static, so it can't read filters; remove IsStatic or Filters.` | A widget with [`IsStatic`](custom-widgets.md#show-text) shows the same whatever the filters are. Remove `IsStatic`, or remove `Filters`. |
| `{identifier}: MinWidth and MinHeight must be at least 1.` | Use 1 or more. |
| `{identifier}: DefaultWidth and DefaultHeight must not be below MinWidth and MinHeight.` | Raise the default size or lower the minimum. |
| `{identifier}: a tile is at most 12 columns wide and 24 rows high.` | Keep sizes within the grid. |

### Extender problems

An [extender](extending-data-sources.md) that doesn't fit its data source stops the site too. `{identifier}` is the extender's and `{source}` the data source's.

| Message | Fix |
|---|---|
| `'{identifier}' (Namespace.Type): the extender identifier is not a valid code name.` | Use letters, digits, `.`, `_` and `-` only. |
| `{identifier}: Namespace.Type is not a concrete extender class.` | Register a non-abstract class that derives from `SqlReportDataSourceExtender` or `SqlReportDataSourceExtender<TSettings>`. |
| `{identifier}: the setting '{name}' of {Class} is also a setting of {OtherClass}, and a tile stores them together. Give it another name.` | Rename the property in the extender's settings class. Names are compared ignoring case, also with the data source's settings ([Add settings](extending-data-sources.md#add-settings)). |
| `{identifier}: the extender identifier is registered more than once.` | Give each registration its own identifier, ignoring case. |
| `{identifier}: it extends '{source}', which is not a registered data source.` | Fix the data source identifier, and check that its assembly is discoverable. A widget can't be extended. |
| `{identifier}: it extends '{source}', which is not an SQL data source.` | Only [SQL data sources](sql-data-sources.md) can be extended. |
| `{identifier}: the filter '{filter}' is not registered.` | Register the filter, or fix the identifier in the extender's `Filters`. |
| `{identifier}: Describe threw InvalidOperationException: An extender can't call From, which belongs to the data source; it can add joins, dimensions, measures, row columns and filters.` (or `Rows`, `RecordsOnly`, `InWorkspace`, `InChannel`) | Remove the call. Use `Join`, `LeftJoin` or `Join(join)` to add a table. |
| `{identifier}: Describe threw ArgumentException: ...` | Fix the class, column, alias or join ([Mistakes in typed declarations](sql-data-sources.md#mistakes-in-typed-declarations)). A class the data source already declares can't be joined again with `Join<TFrom, TInfo>` or `LeftJoin`; read it with `source.Columns.Of<TInfo>`. |
| `{identifier}: Describe threw NullReferenceException: ...` | `Describe` used an injected service or field; use only the builder and static data. |
| `{identifier}, extending {source}: the field identifier '{field}' is declared more than once.` | Rename your field; the data source or an earlier extender has that identifier. |
| `{identifier}, extending {source}: it declares more than one time dimension.` | Declare your date with `AdditionalDate`. |
| `{identifier}, extending {source}: FilterBy names the filter '{filter}' more than once.` | The data source or an earlier extender already applies the filter; remove your `FilterBy`. `OffersFilter` counts too, because it applies its filter itself, and the message then says so. |
| `{identifier}, extending {source}: the row column '{column}' is declared more than once.` | Rename your column; an earlier extender has that identifier. |
| `{identifier}, extending {source}: a row column has an empty identifier, display name or SQL expression.` | Give `RowColumn` all three. |
| `{identifier}, extending {source}: a data source can have at most 5 row columns from its extenders.` | Remove some. The limit is for all extenders of the data source together. |
| `{identifier}, extending {source}: it adds a row column to a data source without detail rows.` | Remove `RowColumn`; this data source lists no single records. |

One mistake shows only when a tile lists rows or records, in the event log: `An extender adds the row column '{column}', which the data source has too. Give the extender's column another identifier.`

A filter the extender names and nothing applies is reported under the data source: `{source}: the registration names the filter '{filter}', but nothing applies it; add FilterBy, or override Where.` Add `FilterBy` or `Where` to the extender, or remove the filter from its `Filters`. A `FilterBy` or `LinksTo` in an extender for a filter that neither the data source nor the extender names is also reported under the data source ([Description problems](#description-problems)).

### Ready-made tiles

A wrong [ready-made tile](ready-made-tiles.md) stops the site with an `OptionsValidationException`. Each problem starts with `Ready-made tile '{identifier}':`.

| Message | Fix |
|---|---|
| `The identifier is not a valid code name.` | Use letters, digits, `.`, `_` and `-` only. |
| `the identifier is used more than once.` | Rename one; case doesn't matter. |
| `The group is empty.` | Pass the heading for the dialog. |
| `It has no view, so a tile made from it would ask to be configured.` | Set `View`. |
| `Tile of {size} is smaller than the minimum of {size}.` or `is outside the 12-column grid or taller than 24 rows.` | Change `Width` and `Height`. |

Other messages are about the title, component, view, properties or extender properties, and are the same as for [dashboards created in code](provisioning-dashboards.md).

### Description problems

These come from a data source's `Describe` ([Writing a data source › Describe the fields](writing-a-data-source.md#describe-the-fields)):

| Message | Fix |
|---|---|
| `{identifier}: it declares more than one time dimension.` | Keep one `TimeDimension`; declare other dates with `AdditionalDate`. |
| `{identifier}: it declares no measure.` | Add at least one `Measure`. |
| `{identifier}: the field identifier '{field}' is declared more than once.` | Field identifiers are unique within the data source, ignoring case. |
| `{identifier}: a field has an empty identifier or display name.` | Fill in both. |
| `{identifier}: the measure '{field}' needs a format other than text.` | Use `Number`, `Percent`, `Duration` or `Currency(...)`. |
| `{identifier}: the field '{field}' has no SQL expression.` | Pass an expression to every field of an `SqlReportDataSource`. |
| `{identifier}: an SQL data source needs From.` | Call `From<TInfo>(alias)` or `From(from)` in `Describe`. |
| `{identifier}: the dimension '{field}' links to the filter '{filter}', which the data source doesn't read.` | Name the filter in the registration's `Filters`, or remove the `LinksTo` ([SQL data sources › Link a dimension to a filter](sql-data-sources.md#link-a-dimension-to-a-filter)). |
| `{identifier}: FilterBy names the filter '{filter}', which isn't in the registration's Filters.` | Name the filter in the registration's `Filters`, or remove the `FilterBy`. |
| `{identifier}: the registration names the filter '{filter}', but nothing applies it; add FilterBy, or override Where.` | Add `FilterBy` in `Describe`, or apply the filter in `Where`; or remove it from `Filters` ([SQL data sources › Narrow by a filter](sql-data-sources.md#narrow-by-a-filter)). |
| `{identifier}: FilterBy names the filter '{filter}' more than once.` | Keep one `FilterBy` for each filter. When the message ends with `OffersFilter counts too, because it applies its filter itself.`, keep either the `OffersFilter` or the `FilterBy`, and offer a filter once. |
| `{identifier}: the dimension '{field}' offers the filter '{filter}', which is registered already; use LinksTo and FilterBy for it, or another identifier.` | Use [`LinksTo` and `FilterBy`](sql-data-sources.md#link-a-dimension-to-a-filter) for the registered filter, or give [`OffersFilter`](filters.md#offer-a-field-that-editors-add) an identifier of your own. |
| `{identifier}: the dimension '{field}' offers the filter '{filter}', whose identifier is not a valid code name.` | Use letters, digits, `.`, `_` and `-` only. |
| `{identifier}: it calls InChannel more than once.` | Keep one `InChannel`. |
| `{identifier}: it calls InWorkspace for {Application} more than once.` | Keep one `InWorkspace` for each application. `{Application}` is the class name, such as `FormsApplication`. |
| `{identifier}: Describe threw ArgumentException: LinksTo('{filter}') must follow the Dimension it links. (Parameter 'filter')` | Call `LinksTo` directly after its `Dimension`. |
| `{identifier}: Describe threw ArgumentException: OffersFilter('{filter}') must follow the Dimension it is about. (Parameter 'filter')` | Call `OffersFilter` directly after its `Dimension`. |
| `{identifier}: Describe threw ArgumentException: The dimension '{field}' stands for the filter '{filter}' already, so it can't stand for '{other}' too. (Parameter 'filter')` | Keep one `LinksTo` or `OffersFilter` for each `Dimension`. |
| `{identifier}: Describe threw ArgumentException: OnMap must follow the Dimension it maps. (Parameter 'sql')` | Call `OnMap` after its `Dimension`, before the next field ([SQL data sources › Show a dimension on a map](sql-data-sources.md#show-a-dimension-on-a-map)). |
| `{identifier}: Describe threw ArgumentException: The column '{column}' is declared more than once. (Parameter 'identifier')` | Give each `Column` of a row source its own identifier, ignoring case. |
| `{identifier}: Describe threw ArgumentException: A currency code is three letters, for example USD. (Parameter 'currencyCode')` | Pass a three-letter code to `ReportFormat.Currency`. |
| `{identifier}: Describe threw ArgumentException: ...` about a class, column, alias or join | Fix the typed declaration ([SQL data sources › Mistakes in typed declarations](sql-data-sources.md#mistakes-in-typed-declarations)). |
| `{identifier}: Describe threw NullReferenceException: Object reference not set to an instance of an object.` | `Describe` used an injected service or field. It runs on an instance without its constructor; use only the builder and static data. |
| `{identifier}: Describe threw {Exception}: {message}` | This message reports any other exception from `Describe`; fix the cause that `{message}` names. |

### Records problems

A data source with a Rows view and no [`[RecordsPermission]`](detail-rows.md#offer-the-records-behind-a-number), or a data source or widget with the attribute that can't offer records, stops the site.

| Message | Fix |
|---|---|
| `{identifier}: it offers the Rows view, whose rows are single records, so it needs RecordsPermission to say who may see them.` | Put `[RecordsPermission]` on the class, or offer the records only behind a number with `RecordsOnly()` instead of `Rows()`. On a row source, add `RecordsOnly()`. |
| `{identifier}: it calls InWorkspace, so it must name the workspaces its tiles read in GetWorkspaces.` | Override `GetWorkspaces` ([Detail rows › Filter records by workspace or channel](detail-rows.md#filter-records-by-workspace-or-channel)). |
| `{identifier}: it calls InChannel, so it must name the channels its tiles read in GetWorkspaces, or a channel application in RecordsPermission.` | Override `GetWorkspaces`, or name `EmailChannelApplication`, `WebPagesApplication` or `HeadlessChannelApplication` in the attribute. |
| `{identifier}: RecordsPermission names an empty application.` | Pass an application's identifier, or no argument. |
| `{identifier}: RecordsPermission has an empty Permission, or an Availability that is not a defined value.` | Set a permission name, or leave `Permission` out; use a `ReportAvailability` member. |
| `{identifier}: RecordsPermission names no application, so the class must name what people need to view in GetWorkspaces.` | Override `GetWorkspaces`, or name an application. |
| `{identifier}: it has RecordsPermission, but doesn't override LoadRecords.` | Override `LoadRecords` in the widget ([Custom widgets › Show records](custom-widgets.md#show-records)), or remove the attribute. |
| `{identifier}: it has RecordsPermission, but describes no records; add Rows, or RecordsOnly to leave out the Rows view.` | Add one of them in `Describe`, or remove the attribute. |
| `{identifier}: it has RecordsPermission and answers queries itself, so it must apply their Selection and say so with AppliesSelection.` | Narrow rows to `query.Selection` in `Query`, and call `AppliesSelection()` ([Detail rows](detail-rows.md#data-sources-that-answer-queries-themselves)). |

An application that isn't registered doesn't stop the site. It logs the warning `RECORDS_APPLICATION`: `RecordsPermission of report component {Identifier} ({Type}) names the application {Application}, which isn't registered, so nobody can list its records.` Use the identifier of an application the site has, such as `OrdersApplication.IDENTIFIER`.

### Other startup errors

| Error | Fix |
|---|---|
| `InvalidOperationException: AddXperienceReporting was called twice. Call it once.` | Remove the second call. |
| `OptionsValidationException: Exclude names '{identifier}', which is not a registered data source or widget.` | Fix or remove the identifier in [`Exclude`](getting-started.md#leave-data-sources-and-widgets-out). A filter's or a ready-made tile's identifier doesn't work there, and a data source's assembly must be [discoverable](getting-started.md#mark-the-assembly-with-your-data-sources). Thrown when the host starts, in one message with any problems of ready-made tiles. |
| `ArgumentException: A currency code is three letters, for example USD.` | Give `IncludeDigitalCommerce` three letters, such as `USD`. Thrown when the site starts. |
| `OptionsValidationException: DataAnnotation validation failed for 'ReportingOptions' members: 'TileTimeout' with the error: 'The field TileTimeout must be between 00:00:01 and 00:05:00.'.` | Set `TileTimeout` from 1 second to 5 minutes. Thrown when the host starts. |
| `OptionsValidationException: DataAnnotation validation failed for 'ReportingOptions' members: 'MaxRangeDays' with the error: 'The field MaxRangeDays must be between 1 and 3650.'.` | Set `MaxRangeDays` from 1 to 3,650. |

### Extender properties in code

`DashboardProvisioner.Ensure` throws `ArgumentException`, and a ready-made tile stops the site, with `The extender properties of '{source}' can hold one instance of the settings class of each of its extenders, and {Class} isn't one or is there twice.` Put only instances of the extenders' settings classes in `ExtenderProperties`, one of each; the data source's own settings go in `Properties` ([Provisioning dashboards](provisioning-dashboards.md#define-and-create-a-dashboard)).

### A data source is missing, with no error

If a data source isn't in the **Add tile** dialog, check the following causes.

- **A developer excluded it.** Check the calls to [`Exclude`](getting-started.md#leave-data-sources-and-widgets-out) in `AddXperienceReporting`.
- **The store, email or member tiles are missing.** **Orders**, **Products sold**, **Emails** and **Members** are off until a developer calls `IncludeDigitalCommerce(currencyCode)`, `IncludeEmailMarketing()` or `IncludeMembers()` in `AddXperienceReporting`. Kentico's `UseCommerce()` doesn't switch the store data sources on. Tiles already on a dashboard keep working ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)).
- **The assembly isn't discoverable.** Registrations are read only from assemblies marked `AssemblyDiscoverable` ([Getting started › Mark the assembly with your data sources](getting-started.md#mark-the-assembly-with-your-data-sources)).
- **The user lacks its permission.** Check its `Permission` ([Permissions in code](developer-permissions.md)).
- **It's for the other marketing setup.** Check its `Availability` ([Customer Data Platform in code](developer-customer-data-platform.md)).

## When a tile fails

A tile that fails shows "This tile couldn't load" to everyone. The details are in the application's log, under the category `XperienceCommunity.Reporting.Loading.TileLoader`, which Kentico's **Event log** application shows for warnings and errors:

| Event | Level | Message | Cause |
|---|---|---|---|
| `LOAD_FAILED` (10) | Error | `Report component {Identifier} failed to load tile {TileId}.` with the exception | Your `Query` or `Load` threw, or the library refused the query's answer. The exception says which. |
| `LOAD_TIMED_OUT` (11) | Warning | `Report component {Identifier} didn't load tile {TileId} within {Timeout}.` | The tile took longer than `TileTimeout` to load ([Caching and limits](caching-and-limits.md)). |
| `RESULT_REFUSED` (12) | Error | `Report component {Identifier} returned a result for tile {TileId} that was refused: {Problem}` | The result broke a [limit](custom-widgets.md#result-shapes-and-their-limits). |
| `NOT_CONFIGURED` (13) | Warning | `Tile {TileId} of report component {Identifier} didn't load, because its settings aren't valid for the user or its view no longer fits.` | Logged when the reader can't edit the dashboard and sees "This tile can't be shown"; an editor sees [Configure this tile](tile-messages.md#configure-this-tile) instead. |

For dashboards that don't arrive by email, see [Setting up email reports › When no email arrives](email-reports-setup.md#when-no-email-arrives).

### Exceptions in `LOAD_FAILED`

| Exception message | Fix |
|---|---|
| `The data source loaded more than 50000 rows, so its totals would be incomplete. Load fewer rows, or total them where they are stored.` | A row source's `Load` returned more than `MaxRows` rows; the number is its `MaxRows`. Narrow the request in `Load` or shorten the range, total the rows where they are stored, such as with an [SQL data source](sql-data-sources.md), or [raise `MaxRows`](writing-a-data-source.md#allow-more-rows). |
| `The data source answered with columns or rows other than those requested.` | Return exactly `query.ResultColumns`, in order, at most `query.Limit` rows, one value per column ([Writing a data source › Answer the query](writing-a-data-source.md#answer-the-query)). |
| `A measure value of the data source is not a number.` | Return numbers, or null, for measures. |
| `A time dimension value of the data source is not a date.` | Return `DateOnly`, `DateTime` or `DateTimeOffset` for the time dimension and additional dates, also from a row source's `date` function. |
| `The data source has more than 50000 groups to fold into "Other"; narrow the range, turn "Other" off or remove the split.` | Choose a shorter range or a dimension with fewer values, or turn **Other** off. A [split Bar or Column](views.md#split-bars-and-columns) reads every combination of bar and part, so there remove the split or shorten the range. |
| `The data source has more than 300 groups to show on a map.` | Choose a shorter range, or use a dimension with one group per country. |
| `The description of the rows isn't valid: ...` | A widget's `ReportData.From` got a description without a measure or with another problem; the message lists them, worded as in [Description problems](#description-problems). Fix the declarations ([Custom widgets › Shape rows with ReportData](custom-widgets.md#shape-rows-with-reportdata)). |
| `The query names a field the data source doesn't describe as ...` | An SQL data source received a query for a field it didn't describe. Usually a stale tile; the library refuses such views before the query, so report it. |
| `The query names a grouping the data source doesn't describe.` (or `a measure`, `a column`) | A row source received a query for a field it didn't describe, or its `GetRowColumns` returned a column that `Describe` didn't declare with `Column`. |
| `The query sorts by a column it doesn't return.` | The cause and the fix are the same as in the row above. |

### Problems in `RESULT_REFUSED`

| Problem | Fix |
|---|---|
| `No result was returned.` | Return a result, or `ReportResult.Empty(...)`. |
| `The text is blank.` | Return a text with more than white space, or `ReportResult.Empty(...)`. |
| `The text has {count} characters; the most is 10000.` | Shorten the text to `TextResult.MaxLength` characters or fewer. |
| `The result has no format.` / `Text format is for table columns only.` | Give a number, percent, duration or currency format. |
| `A series result needs 1 to 6 series.` | Return 1 to 6 series. |
| `A series has no name, no points, or more points than the range has days.` | Name each series; at most one point per day. |
| `A breakdown result holds at most 50 rows.` / `A breakdown row has no label.` | Return 50 rows or fewer, and label each one. |
| `A map holds at most 300 rows.` | Return 300 rows or fewer. |
| `A map row's country code is not two letters A to Z.` | Set `CountryCode` to two capital letters, or null. |
| `A funnel has 2 to 8 steps.` | Return 2 to 8 rows. |
| `A funnel step's value is negative.` | Return 0 or more for every step. |
| `The breakdown's display is not Bar, Column, Donut, Map or Funnel.` | Pass a defined `BreakdownDisplay` value. |
| `A grouped result needs 1 to 50 categories, each with a label.` | Return 1 to 50 categories, each labeled, or `ReportResult.Empty(...)`. |
| `A grouped result needs 1 to 6 parts, each with a name.` | Return 1 to 6 named parts. |
| `A part of a grouped result doesn't have one value, or one records key, per category.` | Give each part as many `Values`, and `RecordsKeys` if set, as there are categories. |
| `A grouped result's display is not Bar or Column.` | Pass `BreakdownDisplay.Bar` or `Column`. |
| `A grouped result's arrangement is not Clustered, Stacked or Stacked100.` | Pass a defined `ReportArrangement` value. |
| `A grouped result stacked to 100% has values below 0, which have no share of a total.` | Return values of 0 or more, or use `ReportArrangement.Stacked` or `Clustered`. |
| `A table result needs 1 to 10 columns, each with a header and a format.` | Return 1 to 10 columns. A Rows view of a data source with more than 10 row columns of its own fails this. |
| `A table result holds at most 500 rows.` | Return 500 rows or fewer. |
| `A table row doesn't have one cell per column.` | Give every row one cell per column. |
| `A cell of column {n} doesn't match the column's format.` | Strings, `DateTime` or `DateOnly` values in text columns; `int`, `long`, `decimal` or finite `double` in the others. |

### All log events

Every event the library and its optional packages log, with its category. Event IDs are unique within a category, not across packages, so filter by category or event name.

| Event | Level | Category | When |
|---|---|---|---|
| `INSTALL` (1) | Error | `XperienceCommunity.Reporting.Data.ReportingModule` | Creating the database tables or checking for system dashboards failed. The site still starts. |
| `SYSTEM_DASHBOARD` (1) | Error | `XperienceCommunity.Reporting.SystemDashboards` | A [system dashboard](provisioning-dashboards.md#system-dashboards) couldn't be created or reset. The entry names its code name and class. |
| `RECORDS_APPLICATION` (2) | Warning | `XperienceCommunity.Reporting.Data.ReportingModule` | `RecordsPermission` names an application that isn't registered ([above](#records-problems)). |
| `LOAD_FAILED` (10), `LOAD_TIMED_OUT` (11), `RESULT_REFUSED` (12), `NOT_CONFIGURED` (13) | Error, Warning, Error, Warning | `XperienceCommunity.Reporting.Loading.TileLoader` | A tile didn't load ([above](#when-a-tile-fails)). |
| `COUNT_FAILED` (14) | Warning | `XperienceCommunity.Reporting.Loading.TileLoader` | Counting the records behind a number failed, so the records panel doesn't say how many you can't view. |
| `MISSING_ACCESS_FAILED` (20) | Warning | `XperienceCommunity.Reporting.Admin.Dashboard.DashboardPage` | Finding who misses access on a dashboard failed, so the warnings about them aren't shown. |
| `EMAIL_REPORT_FAILED` (30), `EMAIL_REPORT_EMPTY` (31), `EMAIL_REPORT_NO_LINK` (32) | Error, Error, Warning | `XperienceCommunity.Reporting.EmailReports.EmailReportSender` | Sending an [emailed report](email-reports-setup.md#when-no-email-arrives) failed, the person may see none of its tiles or none of them loaded, or the email has no link. |
| `TILE_EXPORTED` (40), `TILE_EXPORT_REFUSED` (41) | Information | `XperienceCommunity.Reporting.Export.TileExporter` | A tile was exported, or an export was refused ([Permissions](permissions.md)). |
| `AIRA_DASHBOARD_CREATED` (50) | Information | `XperienceCommunity.Reporting.Aira.DashboardAnalystFunctions` | A dashboard was created through [AIRA](aira-agent.md). |
| `AIRA_AGENT_FAILED` (51) | Error | `XperienceCommunity.Reporting.Aira.DashboardAnalystAgent` | The dashboard analyst couldn't be created, so AIRA answers without it. |
| `AIRA_VERSION_NOT_TESTED` (52) | Warning | `Microsoft.Extensions.DependencyInjection.ReportingAiraExtensions.UntestedVersionWarning` | The Xperience version isn't one the AIRA package was tested with, so the analyst isn't added. |
| `MCP_TOOL_CALLED` (30) | Information | `XperienceCommunity.Reporting.Mcp.ReportingTools` | A coding agent called a tool of the [MCP server](mcp-server.md). |
| `MCP_NOT_MAPPED` (31), `MCP_REFUSED` (32) | Warning | `Microsoft.Extensions.DependencyInjection.ReportingMcpExtensions` | The MCP endpoint wasn't mapped outside Development, or refused a request. |

### "Configure this tile" on every tile of a data source

The tiles' saved views or settings no longer fit the data source: a field identifier was renamed or removed, a settings property was renamed, or a validation rule was added that existing values fail. Keep identifiers stable, or ask editors to reconfigure the tiles ([Data source settings › What is checked on save and on load](data-source-settings.md#what-is-checked-on-save-and-on-load)).

## A save is refused

| Message | Where | What to do |
|---|---|---|
| "With this choice you couldn't see the whole dashboard anymore, so you couldn't edit it. Add yourself or one of your roles first." | **General** or **New dashboard** | Add yourself or one of your roles to **Access to the whole dashboard**, or choose **Everyone with View** ([Choose who can see it](dashboard-views.md#choose-who-can-see-it)). |
| "Who can see this dashboard or its views was changed since you started, and you don't have permission to choose that. Select Revert to published to go on from the saved dashboard." | **Save** in edit mode | Select **Revert to published** in the drop-down of **Save** and make your changes again, or ask someone with **Manage access**. |
| "A chosen value of the filter “{name}” no longer exists. Choose again." | **Apply** in the panel **Filters of the view**, or in **New view** after [Save as view](dashboard-views.md#save-the-filters-youre-using-as-a-view) | Take the value out. In **New view**, close the panel, clear the filter under **Applied filters** and select **Save as view** again. The message also shows for a value that the filter doesn't offer you. |

### Related pages

- [Testing](testing.md)
- [Tile messages](tile-messages.md)
- [Caching and limits](caching-and-limits.md)
