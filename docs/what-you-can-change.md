---
title: What you can change
parent: Developers
nav_order: 15
---

# What you can change

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Find the extension point for what you want to do, and see what the library keeps to itself. You register data sources, extenders, filters, widgets and system dashboards with assembly attributes in an assembly marked `AssemblyDiscoverable` ([Getting started](getting-started.md#mark-the-assembly-with-your-data-sources)), and set everything else in `AddXperienceReporting` or on your classes.

## Data

| I want to ... | Use ... | Page |
|---|---|---|
| Measure data in Kentico's database | `SqlReportDataSource`, or `SqlReportDataSource<TSettings>`, registered with `RegisterReportDataSource` | [SQL data sources](sql-data-sources.md) |
| Measure rows my code loads, such as from an API or a file | `RowReportDataSource<TRow>` or `RowReportDataSource<TRow, TSettings>` | [Writing a data source](writing-a-data-source.md#write-a-row-source) |
| Answer each query myself | `ReportDataSource` or `ReportDataSource<TSettings>` and its `Query` | [Writing a data source](writing-a-data-source.md#answer-the-query) |
| Add fields, measures, joins, filters or conditions to an SQL data source someone else wrote | `SqlReportDataSourceExtender` or `SqlReportDataSourceExtender<TSettings>`, registered with `RegisterReportDataSourceExtender` | [Extending a data source](extending-data-sources.md) |
| Add columns to the records of an SQL data source someone else wrote | `RowColumn` in an extender | [Extending a data source](extending-data-sources.md#add-columns-to-the-records) |
| Group, split and filter by something of the site, such as a team or region | An extender with `Dimension`, `LinksTo` and `FilterBy`, and a `ReportFilter` | [Extending a data source](extending-data-sources.md#group-and-filter-by-something-of-your-own-marketing-teams) |
| Let editors add a field as a filter of a single dashboard | `OffersFilter` after a `Dimension`, in a data source or an extender | [Filters](filters.md#offer-a-field-that-editors-add) |
| Let tiles list single records | `Rows`, `GetRowColumns` and `[RecordsPermission]` | [Detail rows](detail-rows.md) |
| List the records behind a number | `[RecordsPermission]` with `Rows` or `RecordsOnly` | [Detail rows](detail-rows.md#offer-the-records-behind-a-number) |
| Give people the records of their own workspaces or channels | `InWorkspace` and `InChannel` | [Detail rows](detail-rows.md#filter-records-by-workspace-or-channel) |
| List the records behind a widget's figures | `RecordsKey` and `LoadRecords` | [Custom widgets](custom-widgets.md#show-records) |
| Load more than 50,000 rows in a row source | Override `MaxRows` | [Writing a data source](writing-a-data-source.md#allow-more-rows) |
| Change how long results are cached | `CacheMinutes` on the registration | [Caching and limits](caching-and-limits.md#the-result-cache) |
| Choose how values show | `ReportFormat.Number`, `Percent`, `Duration`, `Currency(code)` or `Text` | [Custom widgets](custom-widgets.md#result-shapes-and-their-limits) |

## Tiles

| I want to ... | Use ... | Page |
|---|---|---|
| Show something that dimensions and measures can't express | `ReportWidget` or `ReportWidget<TProperties>`, registered with `RegisterReportWidget` | [Custom widgets](custom-widgets.md) |
| Show a text my code writes | `TextResult` from a widget | [Custom widgets](custom-widgets.md#show-text) |
| Mark a widget as the same whatever the range and filters are | `IsStatic` on `RegisterReportWidget` | [Custom widgets](custom-widgets.md#show-text) |
| Group and total rows in a widget | `ReportData` | [Custom widgets](custom-widgets.md#shape-rows-with-reportdata) |
| Mark a rest row or line, or set a donut's total | `IsOther` and `BreakdownResult.Total` | [Custom widgets](custom-widgets.md#a-rest-row-and-the-donuts-total) |
| Give a tile settings | `IReportSettings` for a data source or extender, `IReportWidgetProperties` for a widget | [Data source settings](data-source-settings.md) |
| Let a setting pick Kentico objects | `CodeNameOptions<TInfo>` | [Data source settings](data-source-settings.md#pick-kentico-objects-by-code-name) |
| Offer finished tiles in **Add tile**, or remove them | `ReportingOptions.ReadyMadeTiles` | [Ready-made tiles](ready-made-tiles.md) |
| Stop marketers from adding a data source or widget, including the library's | `ReportingOptions.Exclude` | [Getting started](getting-started.md#leave-data-sources-and-widgets-out) |
| Offer the store, email or member data sources | `IncludeDigitalCommerce`, `IncludeEmailMarketing`, `IncludeMembers` | [Getting started](getting-started.md#switch-on-the-optional-data-sources) |
| Offer a data source only with or without Customer Data Platform | `Availability` on the registration | [Customer Data Platform in code](developer-customer-data-platform.md) |
| Create dashboards in code | `DashboardProvisioner.Ensure` with a `DashboardDefinition` | [Provisioning dashboards](provisioning-dashboards.md) |
| Ship a dashboard with a site or package, which people can't delete and can reset to the original | A class derived from `SystemDashboard`, registered with `RegisterSystemDashboard` | [Provisioning dashboards](provisioning-dashboards.md#system-dashboards) |
| Leave out the **Marketing overview** dashboard, or let people delete it | `ReportingOptions.CreateFirstDashboard = false` | [Getting started](getting-started.md#options) |

## Filters

| I want to ... | Use ... | Page |
|---|---|---|
| Add a filter to the Filters panel | `ReportFilter`, registered with `RegisterReportFilter` | [Filters](filters.md#register-a-filter) |
| Make a data source or widget follow a filter | `Filters` on the registration, and `FilterBy` or `ReportContext.Filters` | [Filters](filters.md#apply-the-filter) |
| Limit which values a person may see | Override `GetAllowedValues` | [Filters](filters.md#limit-what-a-person-may-see) |
| Replace the library's **Country**, **State**, **Channel** or **Form** filter | A class derived from `CountryFilter`, `StateFilter`, `ChannelFilter` or `FormFilter`, registered under the same identifier | [Filters](filters.md#replace-a-filter-of-the-library) |
| Let some tiles of a data source leave a filter out | Override `ReadsFilter` | [Filters](filters.md#let-a-tile-leave-a-filter-out) |
| Keep a tile in code out of a filter, or fix its values | `TileDefinition.Filters` | [Provisioning dashboards](provisioning-dashboards.md#define-and-create-a-dashboard) |

## Texts and languages

| I want to ... | Use ... | Page |
|---|---|---|
| Change or translate the library's texts | A resource file registered with `RegisterLocalizationResource`, with the library's keys | [Translating and changing texts](translating.md) |
| Show the names I register in the reader's language | Localization expressions, such as `{$acme.reports.visits$}` | [Translating and changing texts](translating.md#translate-the-names-you-register) |

## Access, limits and tools

| I want to ... | Use ... | Page |
|---|---|---|
| Require a permission for a data source or widget | `Permission` on the registration, with `ReportingPermissions` or your own `UIPermission` | [Permissions in code](developer-permissions.md) |
| Require access to the workspaces or channels a tile reads | Override `GetWorkspaces`, returning `ReportWorkspace` or `ReportChannel` | [Permissions in code](developer-permissions.md#workspaces) |
| Change the tile timeout, longest range or export size | `TileTimeout`, `MaxRangeDays`, `MaxExportRows` | [Getting started](getting-started.md#options) |
| Send dashboards by email | `ReportingOptions.EmailReports` | [Setting up email reports](email-reports-setup.md) |
| Let AIRA read a data source's or widget's numbers | `AllowAssistant` on the registration | [Asking AIRA about dashboards](aira-agent.md#choose-which-data-it-may-read) |
| Add the AIRA analyst (experimental) | `AddXperienceReportingAira` | [Asking AIRA about dashboards](aira-agent.md#set-it-up) |
| Let a coding agent build dashboards on my local site | `AddXperienceReportingMcp` and `MapXperienceReportingMcp` | [Building dashboards with a coding agent](mcp-server.md) |
| Set the current time, for example in a test | Register your own `TimeProvider` | [Below](#replace-the-clock) |

### Replace the clock

The library asks the `TimeProvider` in dependency injection for the current time: for today's date on a dashboard and in the check that a range doesn't end after today, for the date ranges of AIRA and the MCP server, and for when emailed reports are due. `AddXperienceReporting` registers `TimeProvider.System` only when no `TimeProvider` is registered yet, and a registration you add afterwards also wins. It is the application's `TimeProvider`, so your replacement affects everything else that asks for one. Some things don't ask it, such as the last-modified time of a dashboard.

## What stays closed, and why

These can't be replaced. The library has no interface, option or base class for them.

| What | Why | What you can do instead |
|---|---|---|
| Who may see a tile or a dashboard | The page, exports, emails and AIRA have to give the same answer, so one set of rules decides: the permission, the workspaces and channels, and the roles and users an editor chooses. | Set `Permission`, override `GetWorkspaces`, or limit a filter's values with `GetAllowedValues`. The permissions of the library's data sources can't be changed; `Exclude` one and write your own. |
| The order filters are applied in | The dashboard's list of filters, view locks, a tile's ignored and fixed values, the reader's choice and limits combine in one way, so a limit can't be undone by another rule. | Change the values each step uses: [`GetAllowedValues`](filters.md#limit-what-a-person-may-see), [`ReadsFilter`](filters.md#let-a-tile-leave-a-filter-out), `TileDefinition.Filters`. |
| Chart types and result shapes | The dashboard has one renderer for each shape, used on screen, in exports and in emails. Only the library's shapes derive from `ReportResult`, and views come from `ReportView`. | Return a number, series, breakdown, table or text result, or `ReportResult.Empty` ([Custom widgets](custom-widgets.md#result-shapes-and-their-limits)). |
| The layout of emailed reports | The library writes the HTML itself. | Change which tiles and views are on the dashboard ([Emailed reports](email-reports.md)). |
| The range presets 7, 30 and 90 days | The default range of a dashboard is one of these three; `DashboardProvisioner` refuses any other. | Readers pick a [custom range](reading-a-dashboard.md#custom-range), up to `MaxRangeDays`. |

### Related pages

- [Getting started](getting-started.md)
- [Extending a data source](extending-data-sources.md)
- [Permissions in code](developer-permissions.md)
- [Troubleshooting](troubleshooting.md)
