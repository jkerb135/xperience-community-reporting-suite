---
title: Home
layout: home
nav_order: 1
---

# Dashboards

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Report dashboards in the Xperience by Kentico administration. Developers define **data sources** in C#: what can be measured, what it can be grouped by, and who may see it. Marketers build **dashboards** from them in the **Dashboards** application: they add a tile, pick a view (a number, a line, bars, a donut, a map, a table or detail rows), choose the date range and filters, and export what they're allowed to as CSV.

Nothing runs on the live site, and nothing is copied: every tile queries the database when it loads, with a short cache.

For the whole picture of what the library does and how its parts fit, read the [Project outline](project-outline.md).

## Marketers

Read and build dashboards in the **Dashboards** application.

1. [Dashboards](dashboards.md): find, create, rename and delete dashboards.
2. [Reading a dashboard](reading-a-dashboard.md): date ranges, the comparison with the previous period, filters and "Show as table".
3. [Building a dashboard](building-a-dashboard.md): add, configure, move, resize and remove tiles.
4. [Views of a dashboard](dashboard-views.md): show roles and users only the tiles meant for them.
5. [Views](views.md): what each view shows and which fields it asks for.
6. [Data sources that come with the library](built-in-data-sources.md): contacts, activities, form submissions, orders, products sold, emails, members and content items, without a developer.
7. [Dashboards by email](email-reports.md): get a dashboard every day, week or month.
8. [Exporting](exporting.md): CSV files of a tile's data.
9. [Walkthrough: form submissions](walkthrough-form-submissions.md): a form's submissions by week, then row by row, then in Excel.
10. [Tile messages](tile-messages.md): what each message on a tile means and what to do.
11. [Customer Data Platform](customer-data-platform.md): what changes when the site uses profiles.

## Administrators

1. [Permissions](permissions.md): who can view, build and delete dashboards, see each data source and export.
2. [Deployment](deployment.md): moving dashboards between environments.
3. [Setting up email reports](email-reports-setup.md): turning them on, privacy and the scheduled task.

## Developers

1. [Getting started](getting-started.md): install the package and register it.
2. [Writing a data source](writing-a-data-source.md): describe what marketers can pick, and load rows or answer their queries.
3. [SQL data sources](sql-data-sources.md): let the library write the SQL from expressions you declare.
4. [Data source settings](data-source-settings.md): per-tile settings drawn with Kentico's form controls.
5. [Detail rows](detail-rows.md): show and export single records, and who sees them.
6. [Filters](filters.md): lists of choices in the dashboard's Filters panel.
7. [Custom widgets](custom-widgets.md): tiles that don't fit dimensions and measures.
8. [Ready-made tiles](ready-made-tiles.md): finished tiles for the Add tile dialog.
9. [Provisioning dashboards](provisioning-dashboards.md): create dashboards in code.
10. [Building dashboards with a coding agent](mcp-server.md): let an agent build and check dashboards on your local site.
11. [Asking AIRA about dashboards](aira-agent.md): an experimental agent for the AIRA chat.
12. [Permissions in code](developer-permissions.md): gate a data source or widget behind a permission.
13. [Customer Data Platform in code](developer-customer-data-platform.md): sources for sites with and without profiles.
14. [Caching and limits](caching-and-limits.md): the result cache, timeouts and size limits.
15. [Report context](report-context.md): the range, previous period and filter values a tile load carries.
16. [Testing](testing.md): check your registrations from a test project.
17. [Troubleshooting](troubleshooting.md): every startup error and what it means.
18. [Known limitations](known-limitations.md): what the library doesn't do yet.
19. [Example site](example-site.md): run the Dancing Goat example with and without Customer Data Platform.
