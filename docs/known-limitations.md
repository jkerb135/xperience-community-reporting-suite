---
title: Known limitations
parent: Developers
nav_order: 140
---

# Known limitations

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

This page lists what the library deliberately doesn't do yet. Each entry explains what the limit means for your site and, where there is one, how to work around it. A later release may lift any of these limits.

## Installation

- **A failed first installation blocks deleting workspaces.** The library creates its database tables when the site starts. If that installation fails at the first start, Kentico can't delete any workspace until a later start installs successfully. The site itself keeps running, and the event log records the failure as "Report dashboards installation failed". Fix the cause named there and restart the site.

## Xperience versions

Kentico's public API doesn't cover everything a reporting application needs, so parts of the library call types in Kentico's `Internal` namespaces, such as `CMS.Scheduler.Internal`. Kentico can change or remove these types in any update, without notice. The library is built and tested with Xperience 32.0.2, and NuGet doesn't stop you from installing a newer version with it.

Before you deploy an update of Xperience, install it on a test site. Open a dashboard, a tile's properties and a dashboard's **General** page there, and check the features below that your site uses.

### Tile properties and dashboard settings

The forms in a tile's properties, on the page that creates a dashboard and on a dashboard's **General** page are built from the attributes on a settings class, such as `[NumberInputComponent]`. Kentico's `IFormItemCollectionProvider`, in `Kentico.Xperience.Admin.Base.Forms.Internal`, turns that class into form fields. The library calls the same service each time a tile loads, to run the validation rules of its stored settings. If an update changes the service, these forms may not open, and tiles can show an error instead of their data.

### Permission checks

Kentico's public permission evaluators check only the signed-in user, and only the application of the page that is open. A dashboard needs more than that: it shows records that belong to other applications, warns editors about people who can't see a tile, and sends emails while nobody is signed in. The library therefore uses these internal services:

| What the library checks | Internal Kentico API | Where you notice it |
|---|---|---|
| Whether a person has a permission in an application | `IApplicationPermissionEvaluator` in `CMS.Membership.Internal` | It decides who may open the records behind a figure, who can be chosen for a dashboard and who gets it by email. |
| Whether another person can view a workspace | `IWorkspaceDataPermissionEvaluator` in `CMS.Workspaces.Internal` | It is used for the dashboards of a workspace, for emails and for the [warnings about missing access](#permissions). |
| Which application belongs to a channel | `IDynamicChannelApplicationDescriptorProvider` in `CMS.ContentEngine.Internal` | Kentico creates an application for each channel, and the library needs its name to check permissions in it. |
| Whether a person can read every page of a website channel | `WebPageAclInfo`, `WebPageAclRoleInfo` and `WebPageAclRolePermissionInfo` in `CMS.Websites.Internal` | It is used for **Content items** tiles, which count the pages of a channel. |

After an update, sign in as a person with few permissions and check that they see only the dashboards and records they should.

### Texts in the administration

The library's English texts are in two resource files, one for the server and one for the administration's client. The attribute `RegisterSystemLocalizationResource`, in `CMS.Localization.Internal`, registers both files as system texts. That lets your site [replace or translate them](translating.md) with a resource file that has the same keys. If an update changes the attribute, the texts may no longer load.

### The Content items data source

The **Content items** data source and its ready-made tiles count content of every type directly in the database. They read the tables behind `ContentItemInfo` and `ContentItemLanguageMetadataInfo`, both in `CMS.ContentEngine.Internal`. The second one holds the status, the dates and the scheduled publishing of each language version. If an update changes these tables or classes, the tiles of this data source stop loading.

### The scheduled task that sends emails

[Dashboards by email](email-reports.md) are sent by a scheduled task named "Report dashboards by email". You find it in the **Scheduled tasks** application. The task itself is registered with Kentico's public `RegisterScheduledTask` attribute, but its schedule isn't: when the site starts with `EmailReports` on and the task has no configuration yet, the library creates one that runs every 15 minutes. It describes that interval with `TaskInterval` and stores it with `SchedulingHelper`, both in `CMS.Scheduler.Internal`. If an update changes these types, creating the schedule on a new site can fail. The dashboards themselves are installed before this step.

### The MCP server

When an AI assistant asks the [MCP server](mcp-server.md) which settings a tile has, the library builds the settings form with the same `IFormItemCollectionProvider`, and reads the label, explanation and choices of each field from it. For fields that let you pick from a list, it reads the choices through `GeneralSelectorPropertiesBase`, in the same namespace. If the form can't be built, the server still describes the settings, but without their labels and choices.

### The AIRA agent

The [dashboard analyst](aira-agent.md) is a separate package, because everything it is built on is internal. It implements `ISpecializedAgent` and marks its tools with `AiraTool` and `RequiresAppPermission`, all in `Kentico.Xperience.Admin.Base.Internal`. NuGet installs this package only with the Xperience versions it was tested with. If a site runs another version anyway, the library leaves the analyst out and logs the warning `AIRA_VERSION_NOT_TESTED`, and AIRA itself keeps working.

## Results

- **Each application instance caches on its own.** Results are kept in the instance's memory for `CacheMinutes`, without clearing when the data changes, and without a size limit unless the site sets one on its memory cache; each result counts as 1 toward that limit, whatever its size. In a web farm, two users on different instances can see figures up to `CacheMinutes` apart. Lower `CacheMinutes` where that matters, or set it to 0.
- **Days are the server's days.** The range, "today" and the day, week and month buckets use the server's time zone, because Kentico stores its own dates, such as when an activity was logged, in the server's local time. Stored values aren't converted: a column that holds UTC moves events near midnight to the neighboring day. Many cloud hosts, Azure App Service among them, run on UTC unless you set a time zone. Times in tables, Rows tiles, the records panel and CSV files show in the user's time zone, so a record near midnight can show a day before or after its bar's day.
- **Filter options are read on every load.** Each tile load where the reader chose a filter value, or whose chart items filter the dashboard, calls the filter's `GetOptions`, and each load of a tile that reads the filter calls `GetAllowedValues`, even when the result is cached. Opening the dashboard reads the choices of every filter it shows. Keep both fast.
- **Hung tiles can hold up the others.** Over HTTP/1.1 a browser opens about six connections to a site. When a service a data source calls doesn't answer, the seventh and later tiles of a dashboard can wait until earlier ones time out, even tiles that don't use the service. Serve the administration over HTTP/2, or give the calls to the service a short timeout of their own, such as `HttpClient.Timeout`.
- **Folding into "Other" reads every group.** A split Line, Bar or Column, or a Bar, Column or Donut with **Other** on, asks the data source for every group (for a split, every combination of bar or period and group), up to 50,000, and adds them up in memory. More groups than that is an error instead of a chart.
- **A split chart has at most 5 parts and Other.** You can't change the number or pick which values get a part. A measure that doesn't add up, such as an average, has no **Other**, so the rest isn't in the chart.
- **A Bar or Column by date holds at most 50 periods.** A longer range shows [a message](tile-messages.md#too-many-periods-for-a-chart) instead of the latest 50. Group by week or month, or use a Line.
- **Parts of a split bar can't be focused with the keyboard.** Use the legend to filter by a part, and **Show as table** for the rest.
- **Colors follow each tile's own ranking.** The same value can have another color in another tile, or after the range or filters change.
- **Only Number tiles compare with last year or a target.** A Line has no line for last year or for a goal, and other views have no comparison.
- **A map holds at most 300 rows.** There is no Top N or **Other** on a map, and it can't pan or zoom, so small countries are hard to see and select with a mouse. **Show as table** lists every value.
- **Only SQL data sources and row sources can offer a Map view.** `OnMap` is a member of their builders, not of `ReportDataSourceBuilder`. For a data source that answers queries itself, return a map from a [custom widget](custom-widgets.md#map-and-funnel).
- **Labels and cells have no length limit.** The limits count series, points, rows and columns, not characters. Only a `TextResult` has one, 10,000 characters. Keep labels and cells short.

## Choices of a filter

These limits concern the filters whose choices are [read from the data](dashboards.md#the-choices-of-a-filter), such as **Order status**, and filters set by a chart item.

- **A list has at most 1,000 values.** The list keeps those with the largest numbers. A value outside the list is refused when a tile loads if someone had chosen it, and a view or tile that sets it names it "(no longer available)".
- **The first open after the cache expires reads the choices.** The queries run while the dashboard page opens, one filter after another, and all together may take as long as one tile (`TileTimeout`). When the time is up, the data sources not read yet have no values in the lists until a later open. A data source that fails has none either.
- **Not every data source gives the values of all dates.** SQL data sources do. A row source or a data source that answers queries itself, when it has a date, gives those of the last `MaxRangeDays` days.
- **Choices ignore view locks and other chosen filters.** A list can offer a value that leaves the tiles empty.
- **A deleted value of a filter that only a chart item set stays until someone clears it.** The browser tab keeps the selected item like any other choice. A dashboard page doesn't read the choices of a filter that isn't on the dashboard's list, because that would run a query for each of them every time the dashboard opens, so it can't notice on a reload that the value is gone. The tiles then say that a filter value isn't one of the filter's options, until the filter is cleared under **Applied filters**.
- **Items of one name are split on a dashboard that filters by any chart item.** When two stored values have the same label, such as a country code and a name typed by hand, a chart shows an item for each, with the stored value in parentheses. Each item needs a value of its own to filter by. Turn off [Filter by any chart item](dashboards.md#filter-by-any-chart-item) and leave the filter off the list to add them up.

## Filters in views

- **A view that locks a filter you are removing needs a second save.** You can remove a filter from the dashboard's list and [lock a view to it](dashboard-views.md#filters-in-a-view), because a lock works without the list. When you do both before you save, **Save** refuses with "The filter … can't be removed, because the view … sets it". The dashboard's draft holds only its first and its latest state, so the check can't tell this from a view that already depended on the filter. Save after you remove the filter, and then lock the view and save again.
- **A subscription can't choose All over the values a dashboard or view opens with.** Where the [dashboard](dashboards.md#values-the-dashboard-opens-with) or the reader's [view](dashboard-views.md#filters-in-a-view) opens with values, an email with nothing chosen for that filter uses them. Choose the values you want instead.
- **The subscription panel doesn't show what the view sets.** It lists a filter that the view locks or leaves out as a field you can change, which has no effect.
- **A view can open with values its reader may not see.** When a developer's [filter limit](filters.md#limit-what-a-person-may-see) leaves none of them, the tiles say that none of this data is available, while the Filters panel shows **All**. Selecting **Apply** there gives the reader the data they may see.
- **An editor can see a stored value instead of a name.** The panel **Filters of the view** shows a value that the filter doesn't offer this editor as the value that is stored, such as a country's code name, followed by "(no longer available)", also when it still exists.
- **Filter values aren't translated between environments.** Continuous integration and deployment carry the values of a view and the fixed values of a tile as stored. The library's **Country**, **State**, **Channel** and **Form** filters store code names, so their values are safe to move. A filter of your own whose values are IDs, or one whose values are read from data that differs on the target, can point to other data or none there, so check those views and tiles after a deployment ([Deployment](deployment.md#what-to-check-after-the-move)).

## Data sources

- **Contact status is today's status.** **Contacts** and **Activities** show whether your site knows a contact now, not when the contact was created or did something, so it gives no conversion rate ([What the figures can't tell you](built-in-data-sources.md#what-the-figures-cant-tell-you)).
- **Contact status figures for the past can change.** Kentico merges contacts with the same email address, and automatic deletion of inactive contacts can raise the share of known contacts in older periods ([What the figures can't tell you](built-in-data-sources.md#what-the-figures-cant-tell-you)).
- **Untracked visitors have no contact status.** Visitors Kentico doesn't track have no contact, so **Anonymous now** isn't all unknown traffic ([What the figures can't tell you](built-in-data-sources.md#what-the-figures-cant-tell-you)).
- **The library can't tell which Xperience features a site uses.** The store, email and member data sources are off until a developer switches them on, and Kentico's `UseCommerce()` doesn't do it ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)).
- **Content items has no history.** It shows how content is now. How it looked last month isn't stored, so you can't report its status or workflow step over time. A tile can follow the date an item was [created or last modified](built-in-data-sources.md#content-items), but only the latest change is stored, so earlier edits aren't counted, and items deleted since aren't either.
- **Content items can't be limited to one workspace or channel.** **Kind** and **Content types** narrow it, but there is no setting for a workspace or a channel. An author who can see only one channel can add a tile only for content types that no other channel uses.
- **Access to a Content items tile is checked when it is saved.** If a person's access changes afterward, or items are created later in a workspace or channel its author can't open, the saved tile still shows to everyone who can see the dashboard, though its rows and records show only to those who can view them. The author is asked again only when they change the tile.
- **Bounces and spam reports of emails are incomplete.** The **Emails** data source counts a bounce only when Kentico records bounces one by one, which it does with bounced email monitoring of a mailbox. It isn't tested with SendGrid, so bounces may not show there. Spam reports aren't available: Kentico keeps them only as a total without a date.
- **Describe has no services.** The fields a data source offers can't depend on the database or on services, such as a dimension per form field. Per-tile choices belong in [settings](data-source-settings.md).
- **A `Where` override hides unapplied filters.** Startup refuses an SQL data source that registers a filter nothing applies, but only while it doesn't override `Where`. With an override, the library can't tell what the code does, so a filter with neither a `FilterBy` nor a condition in `Where` leaves the tiles unfiltered without a warning. Use [`FilterBy`](sql-data-sources.md#narrow-by-a-filter) where you can, and test the rest.
- **Row sources group in memory.** A `RowReportDataSource` holds all the rows `Load` returns, up to `MaxRows` (50,000 by default), in memory while the tile loads, and groups them there. More rows is an error. For large Kentico tables, use an [SQL data source](sql-data-sources.md).
- **Other data sources can hide an unapplied filter too.** Startup can't tell whether a row source, or a data source that answers queries itself, applies a filter its registration names. A filter with neither a `FilterBy` nor handling in `Load` or `Query` leaves the tiles unfiltered without a warning.
- **Rows have at most 10 columns.** There's no column picker: a Rows view shows every column `GetRowColumns` returns, and more than 10 is an error. Return the 10 most useful, as the **Form submissions** data source does. [Extenders](extending-data-sources.md#add-columns-to-the-records) can add 5 more, which nobody can hide per tile either.
- **SQL row columns are plain column names.** In an SQL data source, a row column's identifier is selected as a column of the `From` tables, as written. It can't be an expression or a name that needs brackets. An extender's `RowColumn` can.
- **A join can break a Rows view and records.** A row column is selected by its name alone, so when an [extender](extending-data-sources.md) joins a table that has a column of the same name, the data source's Rows view and its records fail. In the join, select only the columns you need, under names of your own.
- **Extenders work only with SQL data sources.** A row source or a data source that answers queries itself can't be extended. Write your own data source instead.
- **Orders and Products sold have one currency.** Xperience stores amounts without a currency, so a store that sells in several gets sums that mix them ([The currency](built-in-data-sources.md#the-currency)). Write a data source of your own that groups by the currency your site stores.
- **SQL sources describe themselves for every query.** `Describe` of an SQL data source runs at startup and again for each query, and that of a row source at startup and again for each load, so keep it to the builder calls.
- **Measure names don't switch with Customer Data Platform.** `CustomerDataPlatformDisplayName` renames the data source or widget only; field and measure display names stay the same in both modes. The **Profiles** data source therefore counts "New contacts", and **Activities** counts "Unique contacts"; both figures are profiles.

## Test traffic

- **There is one rule for the whole site.** It applies to every dashboard, workspace and person, and no tile can opt out ([Test traffic](test-traffic.md)).
- **Only Activities follows it.** Contacts, form submissions and every other data source count what testers did. The library's records of the same people and forms are unchanged.
- **Your own queries need a call.** Custom widgets and data sources that read `OM_Activity` follow the rule only when they call [`TestTraffic.LeaveOut`](sql-data-sources.md#leave-test-traffic-out-of-your-own-queries). Their tiles, exports and emails don't say that test traffic is left out, and their cached results follow a changed rule only after `CacheMinutes`.
- **An SQL data source of your own can't await the call.** `SqlReportDataSource.Where` is synchronous and `LeaveOut` isn't.
- **The rule costs query time.** Measured with 200,000 activities on one processor, before caching: about 0.05 s without a rule, 0.4 s with one condition and 0.8 s with two. The condition that `LeaveOut` adds looks for the rule in all activities, not only in those of your range.
- **Visited site and Referring site read the start of an address.** The domain is taken from the first 300 characters, and at most 253 characters of it.

## Show records

- **Table tiles offer no records.** Neither do Rows tiles, which already list them, or **Other** items.
- **The number of records can differ from the figure.** The panel lists every record in the selection, also ones a measure leaves out, such as rows without a value for an average, or repeats for a count of distinct values. The example site's widgets that count contacts can list fewer: an activity stays when its contact is deleted. The numbers of records left out for your permissions are counted when the panel opens, so they can differ from a cached figure too.
- **Activities doesn't check a form's workspace.** The records of **Activities** list form submission activities to people with its own permissions (**Contact management**, or **Profiles**), whatever workspace the form is in.
- **An exported file doesn't say that rows were left out.** The CSV file of a Rows tile holds only the rows the person may see, so two people can get different files of one tile.
- **A map's combined row can offer none.** On a [data source tile](views.md#map), the entry under **Not on the map:** that adds up several groups has no records when one of them has a country code that isn't two letters.
- **The panel lists at most 500 records and doesn't export.** Its pages and sorting cover only those records, so a sorted column shows the order within the newest 500, not the whole selection. Choose a shorter range or filter the dashboard to see others.

## Permissions

- **A filter limit reaches only tiles that apply the filter.** A [limit](filters.md#limit-what-a-person-may-see) doesn't narrow a tile whose data source or widget doesn't name the filter, or whose `ReadsFilter` returns `false` for it, nor a row source, `Where` override or widget that doesn't apply the values. For sensitive data, name and apply the filter, or require a permission.
- **A tile doesn't say that it is limited.** Two people can see different numbers in the same tile, and nothing on it tells why.
- **A limit that throws stops more than a tile.** The dashboard page and the subscription panel call `GetAllowedValues` to list their choices, so they don't load while it throws for a filter they offer.
- **The warning about missing access uses Kentico's internal services.** Kentico's public API checks only the signed-in user, so the [warning for editors](permissions.md#see-who-cant-view-a-dashboards-tiles) relies on services that an update of Xperience can change. If they fail, the warning disappears and the application log says so. The same services decide which people can be chosen for a dashboard and who gets it by email, so test those too after an update.
- **Hiding a tile leaves gaps beside tiles that stay.** Only rows that hidden tiles leave empty close up. An empty space beside a visible tile stays, and tiles never move sideways, so people see a layout with holes. Put tiles meant for one audience in rows of their own.
- **The warning checks every user when a dashboard opens.** On a site with thousands of administration users it can take a while to appear. The tiles don't wait for it.
- **Seeing a dashboard shows its data.** Whoever can see a dashboard or view sees the figures of its saved tiles, without **Marketing data** and without access to the workspaces it reads. Single records are [checked separately](permissions.md#who-can-show-records). A new view starts as **Everyone with View** when its author has the **Manage access** permission, and otherwise for administrators only. A dashboard created in code without `IsRestricted` is open to everyone with **View** too. A permission a developer declared still applies. A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access. People are chosen by hand on each environment, because continuous integration carries who can see something as a choice but not its roles and users. The MCP server and the C# export don't show or create views, and the code for a restricted dashboard creates one for administrators only.
- **Unsaved changes aren't merged.** Each editor has one unsaved copy of a dashboard. **Save** publishes all of it, and when somebody else saved first it either replaces their version whole or is given up with **Revert to published**. Two people's changes to one dashboard can't be combined.
- **Saves at almost the same moment aren't detected.** Normally the library notices that somebody else saved first and asks before it replaces their version. When two editors select **Save** within the same fraction of a second, the later save replaces the earlier one without asking.
- **Unsaved changes stay until someone discards them.** They aren't deleted when old, only with the dashboard or the user, and continuous integration doesn't carry them.
- **The warning about totals doesn't count every source.** It counts only workspaces and channels that a data source or widget names in `GetWorkspaces`, and those of a channel application it names for its records. So **Emails** counts every email channel, also one without emails of the tile's purpose. **Activities** doesn't name the workspaces of forms. The **Marketing data** permission isn't counted.
- **Dashboards has no workspace permissions of its own.** Kentico has no public way for a library to add an application to a role's workspace permissions, so **View** in Content hub or Forms opens the dashboards of a workspace ([Keep a dashboard to one workspace](permissions.md#keep-a-dashboard-to-one-workspace)). Creating, changing and deleting aren't separate per workspace either: a role with **Update** can change every dashboard it can open.
- **The list doesn't say which dashboards are shared.** Under **All dashboards** nothing tells a shared dashboard from one of a workspace. Switch to a workspace to see which are its own.

## Email reports

- **Only users of the administration can be subscribed**, not outside addresses.
- **Subscriptions are listed per dashboard.** There's no list of all subscriptions of a site or of one person.
- **Emails show tables instead of charts.** Email clients don't show the dashboard's charts, so a Line, or a Bar or Column by date, becomes its last 14 points, and the other views at most 10 rows. Rows tiles, and tables of custom widgets, show only a note to open the dashboard.
- **Someone who may see no tile gets no email, and isn't told.** The event log notes it, but the **Subscriptions** list still shows the person as if emails arrive.
- **The period follows the schedule.** There's no date range of your own for an email.
- **Times, numbers and dates follow the server's settings.** Scheduled emails use its time zone and language, not the subscriber's, and amounts show the currency's code, such as "415.42 USD".
- **Reports are written one after another.** When many are due at the same hour and the tiles are slow, the last ones arrive late. A tile that fails isn't tried again in the same run, so it shows as failed for every subscriber with the same period and filters, also one with other [limits](filters.md#limit-what-a-person-may-see).
- **A report that fails halfway is lost.** It's recorded as sent before it's written, so that nobody gets it twice. The error is logged and the next one comes as usual.
- **The layout can't be changed** (the [wording can](translating.md)), and the link always uses `/admin`.

## Languages

- **Stored names don't change with the reader.** A tile's title and description, and dashboard names, stay in the language they were saved in.
- **Developer and AI texts are English.** Exceptions, startup checks, log entries, the scheduled task's name and what the MCP server and AIRA tell an AI model aren't translated.
- **One chart label stays English.** The charts' "Zoom Out" screen reader label comes from amCharts.

## Exporting and printing

- **The whole file is in memory.** An export is made on the server and sent in one piece. 50,000 rows of four columns, 4.4 MB, took half a second on a development computer; test a higher `MaxExportRows` on your site first.
- **Tiles can be exported only as CSV.** There's no Excel file and no choice of columns or separator. In countries where Excel expects semicolons, use its **Data › From Text/CSV** import.
- **The row count of refused data isn't known.** The library stops reading one row past the limit, so the message says "more than".
- **Printing is landscape and waits a fixed time.** Chrome and Edge don't offer portrait. After the last tile has loaded, the page gives the charts 3.5 seconds to draw, so a slower chart can [print](dashboards.md#print-a-dashboard) half drawn.

## AIRA

- **The dashboard analyst is experimental.** It relies on internal parts of Xperience, so each package works only with the Xperience versions it was tested with ([Xperience versions](aira-agent.md#xperience-versions)).
- **AIRA can't choose filters.** AIRA reads tiles with the filter values of the person's [view](dashboard-views.md#filters-in-a-view), and otherwise at **All**. It can't choose others.
- **You can't change which of the library's data sources AIRA may read.** It can read **Contacts**, **Form submissions**, **Products sold**, **Emails** and **Members**, and can't read **Activities**, **Orders** and **Content items** ([Choose which data it may read](aira-agent.md#choose-which-data-it-may-read)).

## Widgets

- **`ReportData` can't detect a `FilterBy` whose filter the registration doesn't name.** A custom widget gets only the values of the filters in its registration's `Filters`, and nothing compares the two, at startup or on load. The tile stays unfiltered without a warning. Name every filter of a `FilterBy` in `Filters`.
- **A widget that ignores its cancellation token keeps running.** At the timeout the tile shows an error, but the library can't stop code that doesn't observe the token; its query runs on in the background. Pass the token to every call.

### Related pages

- [Caching and limits](caching-and-limits.md)
- [Troubleshooting](troubleshooting.md)
- [Testing](testing.md)
