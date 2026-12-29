---
title: Home
layout: home
nav_order: 1
---

# Dashboards

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

This library adds report dashboards to the Xperience by Kentico administration. Marketers build them from data sources that developers define in C#.
{: .lede }

Developers define **data sources** in C#: what can be measured, what it can be grouped by, and who may see it. Marketers build **dashboards** from them in the **Dashboards** application: they add a tile, pick a view (a number, a line, bars, columns, a donut, a map, a table or detail rows), choose the date range and filters, and export what they're allowed to as CSV.

Nothing runs on the live site, and nothing is copied: every tile queries the database when it loads, with a short cache.

For the whole picture of what the library does and how its parts fit, read the [Project outline](project-outline.md).

<div class="paths" markdown="1">
<section markdown="1">

## Marketers

Read and build dashboards in the **Dashboards** application.

1. [Dashboards](dashboards.md)<span>Find, create, rename and delete dashboards.</span>
2. [Reading a dashboard](reading-a-dashboard.md)<span>Change the date range, read comparisons, filter the dashboard and use "Show as table".</span>
3. [Building a dashboard](building-a-dashboard.md)<span>Add, configure, move, resize and remove tiles.</span>
4. [Views of a dashboard](dashboard-views.md)<span>Show roles and users only the tiles meant for them.</span>
5. [Views](views.md)<span>Learn what each view shows and which fields it asks for.</span>
6. [Data sources that come with the library](built-in-data-sources.md)<span>Count contacts, activities, form submissions, orders, products sold, emails, members and content items without a developer.</span>
7. [Dashboards by email](email-reports.md)<span>Get a dashboard every day, week or month.</span>
8. [Test traffic](test-traffic.md)<span>Leave visits from testers and staging sites out of the activity numbers.</span>
9. [Exporting](exporting.md)<span>Download a tile's data as a CSV file.</span>
10. [Walkthrough: form submissions](walkthrough-form-submissions.md)<span>Count a form's submissions by week, list them row by row and open them in Excel.</span>
11. [Tile messages](tile-messages.md)<span>Learn what each message on a tile means and what to do.</span>
12. [Customer Data Platform](customer-data-platform.md)<span>See what changes when the site uses profiles.</span>

</section>
<section markdown="1">

## Administrators

1. [Permissions](permissions.md)<span>Decide who can view, build and delete dashboards, see each data source and export.</span>
2. [Deployment](deployment.md)<span>Move dashboards between environments.</span>
3. [Setting up email reports](email-reports-setup.md)<span>Turn email reports on, and read about privacy and the scheduled task.</span>

</section>
<section markdown="1">

## Developers

1. [Getting started](getting-started.md)<span>Install the package and register it.</span>
2. [Writing a data source](writing-a-data-source.md)<span>Describe what marketers can pick, and load rows or answer their queries.</span>
3. [SQL data sources](sql-data-sources.md)<span>Let the library write the SQL from expressions you declare.</span>
4. [Data source settings](data-source-settings.md)<span>Add settings for each tile, drawn with Kentico's form controls.</span>
5. [Detail rows](detail-rows.md)<span>Show and export single records, and who sees them.</span>
6. [Filters](filters.md)<span>Add lists of choices to the dashboard's Filters panel.</span>
7. [Custom widgets](custom-widgets.md)<span>Build tiles that don't fit dimensions and measures.</span>
8. [Ready-made tiles](ready-made-tiles.md)<span>Offer finished tiles in the Add tile dialog.</span>
9. [Provisioning dashboards](provisioning-dashboards.md)<span>Create dashboards in code.</span>
10. [Building dashboards with a coding agent](mcp-server.md)<span>Let an agent build and check dashboards on your local site.</span>
11. [Asking AIRA about dashboards](aira-agent.md)<span>Use an experimental agent in the AIRA chat.</span>
12. [Permissions in code](developer-permissions.md)<span>Gate a data source or widget behind a permission.</span>
13. [Customer Data Platform in code](developer-customer-data-platform.md)<span>Write data sources for sites with and without profiles.</span>
14. [Caching and limits](caching-and-limits.md)<span>Set the result cache and timeouts, and learn the size limits.</span>
15. [Report context](report-context.md)<span>Read the range, previous period and filter values that each tile load carries.</span>
16. [Testing](testing.md)<span>Check your registrations from a test project.</span>
17. [Troubleshooting](troubleshooting.md)<span>Look up every startup error and what it means.</span>
18. [Known limitations](known-limitations.md)<span>Learn what the library doesn't do yet.</span>
19. [Example site](example-site.md)<span>Run the Dancing Goat example with and without Customer Data Platform.</span>

</section>
</div>
