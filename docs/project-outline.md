---
title: Project outline
nav_order: 5
---

# Project outline

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

XperienceCommunity.Reporting adds report dashboards to the Xperience by Kentico administration. It rebuilds the Reporting module of Kentico 13 with a modern UI, data sources described in C# instead of report SQL, and access rules per dashboard. It is built against Xperience by Kentico 32.0.2 on .NET 10.

## Summary

- **Marketers** build dashboards of tiles (numbers, lines, bars, columns, donuts, tables, detail rows) and texts, with a date range, filters, numbers compared with the previous period, last year or a target, print or PDF, CSV export and email subscriptions.
- **Administrators** keep dashboards in workspaces and give roles and users views with their own tiles, layout and filter values, so one dashboard serves several audiences.
- **Developers** register data sources and widgets as C# classes. SQL data sources can be described with typed tables and columns instead of SQL text, and row sources group data loaded from anywhere.
- **AI tools** build and check dashboards through a local MCP server, and an experimental AIRA agent answers questions in the administration.

## Packages and architecture

| Package | Role |
|---|---|
| XperienceCommunity.Reporting | Admin pages, tile loader, data sources, filters, email reports |
| XperienceCommunity.Reporting.Mcp | Not released yet. Local MCP server for coding agents ([Building dashboards with a coding agent](mcp-server.md)) |
| XperienceCommunity.Reporting.Aira | Not released yet. Experimental agent for the AIRA chat ([Asking AIRA about dashboards](aira-agent.md)) |

![Marketers, AI tools and subscribers reach the admin UI, tile loader and email reports of the library; the tile loader asks the data sources, which query the Kentico database](assets/images/project-outline/architecture.png)

Every tile load goes through the tile loader, which checks access and filters, then asks the registered data source. Email reports take the same path.

## Features

| Area | Features |
|---|---|
| Dashboards | Grid layout with drag and resize, Save and Revert to published, clone, workspaces with a switcher, views per role or user, print and save as PDF ([Dashboards](dashboards.md)) |
| Tiles | Number compared with the previous period, the same period last year or a target, Line (by measure or split by a dimension), Bar and Column (whole, or split into side-by-side, stacked or 100% stacked parts), Donut, Map, Table, detail Rows, funnels from custom widgets, text tiles, ready-made tiles ([Views](views.md)) |
| Filtering | Date range presets and a custom range; Country, State, Channel and Form filters, each with one or more values; choices and data limited per person; extra filters added and filters hidden per dashboard, preset or locked per view, and ignored or fixed per tile; selecting a bar, column, part, slice or line to filter ([Reading a dashboard](reading-a-dashboard.md)) |
| Data sources | Activities, Contacts, Form submissions, Emails, Orders, Products sold, Members, Content items, with Customer Data Platform support ([Data sources that come with the library](built-in-data-sources.md)) |
| Sharing data | CSV export of a tile, dashboards by email on a schedule with saved filters ([Exporting](exporting.md), [Dashboards by email](email-reports.md)) |
| Setup | Options that leave out the tiles of an area a site doesn't use, such as digital commerce ([Getting started](getting-started.md)) |

## Extensibility for developers

Developers add data by registering classes; marketers then build tiles from them without code.

| Extension point | What it does |
|---|---|
| `ReportDataSource` | Describes fields (time dimension, dimensions, measures, detail rows) and answers queries ([Writing a data source](writing-a-data-source.md)) |
| `SqlReportDataSource` | Lets the library write the query from declared expressions, as SQL text or typed with `From<TInfo>`, `Join`, `Dimension<T>`, `Count`, `Sum<T>` and `Average<T>` ([SQL data sources](sql-data-sources.md)) |
| `RowReportDataSource` | Groups and computes rows loaded from anywhere, such as an API, a file or a content query ([Writing a data source](writing-a-data-source.md#write-a-row-source)) |
| `FilterBy` | Narrows an SQL or row data source to the values chosen in a filter ([Filters](filters.md#apply-the-filter)) |
| `LinksTo` | Links a dimension to a dashboard filter, so selecting its bar, column, part, slice or line sets the filter |
| `OffersFilter` | Lets editors add a dimension as a filter of their dashboard ([Filters](filters.md#offer-a-field-that-editors-add)) |
| `ReportWidget<TProperties>` | A tile of its own with a properties form ([Custom widgets](custom-widgets.md)) |
| `ReportData` | Shapes the rows a custom widget loaded into a result, as a row source would ([Custom widgets](custom-widgets.md#shape-rows-with-reportdata)) |
| `ReportFilter` | A list of choices in the Filters panel, whose options can depend on the person viewing, and which can [limit what each person sees](filters.md#limit-what-a-person-may-see) |
| Dashboards in code | Dashboards declared in C# and created at startup ([Provisioning dashboards](provisioning-dashboards.md)) |

Startup refuses a registration that can't work, with a message naming the problem ([Troubleshooting](troubleshooting.md)).

## Access and permissions

A dashboard's own access settings decide who sees its data ([Permissions](permissions.md)).

- Administrators and roles with the View permission see the main dashboard.
- The main dashboard and each view can be limited to chosen roles and users, with tiles moved or hidden per view ([Views of a dashboard](dashboard-views.md)).
- Dashboards belong to workspaces, and the switcher lists only those the person can view.
- Filter choices can depend on the person, such as only the channels or forms they may see.
- A developer can limit the filter values a person sees, on every tile that applies the filter ([Filters](filters.md#limit-what-a-person-may-see)).
- Email subscriptions go to administration users only.

## Quality

- Tests drive tiles, loading, registration, access, drafts, exports and email reports through the library's public surface; the admin client has its own tests ([Testing](testing.md) covers tests for your registrations).
- Changes to the data sources that come with the library are compared before and after on the example database.
- The C# samples in these pages are compiled from the example site, and a test keeps them in step.
- The build treats code-style problems as errors, and GitHub workflows build and test every change.

## Roadmap

1. **Dashboard interaction:**
   - a date choice per tile (done);
   - reports on created content (done);
   - the records behind a number;
   - comparisons with last year or a target (done);
   - text tiles (done);
   - examples for expiring content and overdue orders (done).
2. **First preview:** a final check of installation, deployment and emails, then the packages go to nuget.org.
3. **Feedback:** changes to the API and the administration screens based on what people report about the preview.
4. **Custom charts:** developers add their own React charts, such as a heatmap or a Sankey diagram, and marketers choose which fields fill them.
5. **Content history:** a data source and a ready-made tile for how often content was published, week by week, and by whom. It needs Kentico's content versioning to be on.

## Known limitations

What the library doesn't do yet is listed in [Known limitations](known-limitations.md). For example, only users of the administration can be subscribed to dashboards by email.
