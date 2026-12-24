---
title: Developers
nav_order: 4
has_children: true
---

# Developers

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Install the package, register data sources, filters and custom widgets with assembly attributes, and decide who may see what. Marketers build the dashboards; you decide what they can measure. Every sample on these pages is code from the example site, which the build compiles. Start with [Getting started](getting-started.md); to see it all running, use the [Example site](example-site.md).

| To do this | Read this |
|---|---|
| See every extension point, and what can't be replaced | [What you can change](what-you-can-change.md) |
| Install the package and turn the Dashboards application on | [Getting started › Install the package](getting-started.md#install-the-package) |
| Change the tile timeout or the longest date range | [Getting started › Options](getting-started.md#options) |
| Find out what is checked when the site starts | [Getting started › What is checked at startup](getting-started.md#what-is-checked-at-startup) |
| Register a data source | [Writing a data source › Register it](writing-a-data-source.md#register-it) |
| Choose between SQL, rows and your own queries | [Writing a data source › Pick a base class](writing-a-data-source.md#pick-a-base-class) |
| Group rows from an API, a file or a content query | [Writing a data source › Write a row source](writing-a-data-source.md#write-a-row-source) |
| Count published content items, such as articles | [Writing a data source › Read content items](writing-a-data-source.md#read-content-items) |
| Read an external API, such as a web analytics service | [Writing a data source › Read an external API](writing-a-data-source.md#read-an-external-api) |
| Describe the date, dimensions and measures marketers can pick | [Writing a data source › Describe the fields](writing-a-data-source.md#describe-the-fields) |
| Mark a measure that can't be added up across groups | [Writing a data source › Measures that can't be added up](writing-a-data-source.md#measures-that-cant-be-added-up) |
| Answer a `ReportQuery` | [Writing a data source › Answer the query](writing-a-data-source.md#answer-the-query) |
| Let the library write the SQL | [SQL data sources › Declare the expressions](sql-data-sources.md#declare-the-expressions) |
| Narrow every query with `Where` and Kentico's `WhereCondition` | [SQL data sources › Add conditions](sql-data-sources.md#add-conditions) |
| Read a different table per tile, such as one per form | [SQL data sources › Pick the table from the settings](sql-data-sources.md#pick-the-table-from-the-settings) |
| Add fields, filters or conditions to an SQL data source someone else wrote, such as one of the library | [Extending a data source](extending-data-sources.md) |
| Find out why marketers' choices can't inject SQL | [SQL data sources › Why values can't inject SQL](sql-data-sources.md#why-values-cant-inject-sql) |
| Give a data source settings with Kentico's form controls | [Data source settings › Write the settings class](data-source-settings.md#write-the-settings-class) |
| Fill a drop-down from the database | [Data source settings › Options providers](data-source-settings.md#options-providers) |
| Validate settings and show fields conditionally | [Data source settings › Validation rules](data-source-settings.md#validation-rules) and [Visibility conditions](data-source-settings.md#visibility-conditions) |
| Know when settings are checked | [Data source settings › What is checked on save and on load](data-source-settings.md#what-is-checked-on-save-and-on-load) |
| Offer detail rows | [Detail rows › Offer detail rows](detail-rows.md#offer-detail-rows) |
| Add a filter to the dashboard's Filters panel | [Filters › Register a filter](filters.md#register-a-filter) |
| Apply a filter in a data source or widget | [Filters › Apply the filter](filters.md#apply-the-filter) |
| Limit which data each person sees, such as one country | [Filters › Limit what a person may see](filters.md#limit-what-a-person-may-see) |
| Build a tile that dimensions and measures can't express | [Custom widgets › Write a widget](custom-widgets.md#write-a-widget) |
| Group, bucket and total the rows a widget loaded | [Custom widgets › Shape rows with ReportData](custom-widgets.md#shape-rows-with-reportdata) |
| Know what a widget may return | [Custom widgets › Result shapes and their limits](custom-widgets.md#result-shapes-and-their-limits) |
| Offer finished tiles in the **Add tile** dialog | [Ready-made tiles › Add a ready-made tile](ready-made-tiles.md#add-a-ready-made-tile) |
| Create dashboards in code | [Provisioning dashboards › Define and create a dashboard](provisioning-dashboards.md#define-and-create-a-dashboard) |
| Ship a dashboard with a site or package | [Provisioning dashboards › System dashboards](provisioning-dashboards.md#system-dashboards) |
| Let a coding agent build and check dashboards on your local site | [Building dashboards with a coding agent](mcp-server.md) |
| Turn a dashboard into C# | [Building dashboards with a coding agent › Take the dashboard to other sites](mcp-server.md#take-the-dashboard-to-other-sites) |
| Let people ask AIRA about their dashboards (experimental) | [Asking AIRA about dashboards](aira-agent.md) |
| Choose which data AIRA may read | [Asking AIRA about dashboards › Choose which data it may read](aira-agent.md#choose-which-data-it-may-read) |
| Require a permission for a data source or widget | [Permissions in code › Require a permission](developer-permissions.md#require-a-permission) |
| Add a permission of your own | [Permissions in code › Custom permissions](developer-permissions.md#custom-permissions) |
| Support sites with and without Customer Data Platform | [Customer Data Platform in code](developer-customer-data-platform.md) |
| Set how long results are cached | [Caching and limits › The result cache](caching-and-limits.md#the-result-cache) |
| Know the size limits of a tile | [Caching and limits › Limits](caching-and-limits.md#limits) |
| Use the range, previous period and filter values of a load | [Report context](report-context.md) |
| Check your registrations from a test project | [Testing › Check the registrations](testing.md#check-the-registrations) |
| Understand a startup error | [Troubleshooting › Startup errors](troubleshooting.md#startup-errors) |
| Find out why a tile shows an error | [Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails) |
| Translate or change the texts people see | [Translating and changing texts](translating.md) |
| Know what the library doesn't do yet | [Known limitations](known-limitations.md) |
| Run the example site, with or without Customer Data Platform | [Example site](example-site.md) |
