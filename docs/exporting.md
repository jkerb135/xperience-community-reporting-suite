---
title: Exporting
parent: Marketers
nav_order: 50
---

# Exporting

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Download what a tile shows as a CSV file you can open in Excel or any spreadsheet. Export works while reading a dashboard and in edit mode. In edit mode it exports the tile as it is in your unsaved changes, with the properties you applied. Your role needs the **Export** permission of the **Dashboards** application ([Permissions](permissions.md)); without it there's no **Export CSV** button.

## Export a tile

1. Point at the tile, or move the keyboard focus into it.
2. Select **Export CSV** (down arrow). The file downloads, and a message says how many rows it has, for example "Exported 12 rows."

![The Export CSV button in a tile's top corner](assets/images/exporting/export-button.png)

You can export every tile that shows data, which leaves out a [text](building-a-dashboard.md#add-a-text). The file holds the tile's data for the range and filters in use right now, including what the [view](dashboard-views.md#filters-in-a-view) and the tile's [ignored filters and fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) set:

| View | The file holds |
|---|---|
| Number | The file holds the figure, and what the tile compares it with in the column **Previous period**, **Same period last year** or **Target**. |
| Line, Bar, Column, Donut, Map, Funnel | The file holds the numbers of [Show as table](reading-a-dashboard.md#see-a-charts-numbers-as-a-table), not the picture. A Bar, Column or Donut by date writes each period's first day, such as `2026-11-01` for November. A [split Bar or Column](views.md#split-bars-and-columns) writes one row per bar and one column per part, empty where a part has no value. |
| Table, Rows | The file holds every row for the range and filters, not only the first ones the tile shows. A tile of a [custom widget](custom-widgets.md) exports the rows it shows. |

- Column headers are the names you see on the tile, such as "Country" and "New contacts".
- Numbers are written in full, without currency signs or thousands separators, so a spreadsheet can calculate with them. The header names the currency, for example "Revenue (USD)", and durations are in seconds.
- Times are written in your time zone, such as `2026-12-20 17:41:51`, and the column header names the zone, for example "Submitted (America/Chicago)". If your browser's zone isn't known to the server, the server's zone is used and named. Days without a time stay as they are, such as `2026-12-20`. The range is still in [the server's days](reading-a-dashboard.md#change-the-date-range), so a time near midnight can show a day outside it.
- The data is read again for the export, so it's current even if the tile was showing a result from a few minutes ago ([Caching and limits](caching-and-limits.md)).

The file is named after the dashboard, the tile and the range, for example `marketing-overview-contact-us-submissions-2026-11-21-2026-12-20.csv`.

When a tile of **Activities** leaves out [test traffic](test-traffic.md), the name ends with "without test traffic", for example `marketing-overview-top-pages-2026-11-29-2026-12-28-without-test-traffic.csv`. The file itself holds only the data, so a program that reads it isn't disturbed by a note.

You can export a [Rows](views.md#rows) tile only if you may see its rows. The file holds only the rows your permissions let you see, and doesn't say that others were left out ([Permissions › Who can show records](permissions.md#who-can-show-records)).

A Rows tile can hold personal data, such as the names and email addresses people entered in a form. Store and share the file according to your organization's data protection policy. Administrators can see who exported what ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

## The row limit

An export holds at most 50,000 rows, unless a developer set another limit. When the data has more, nothing is downloaded and a message says so: "This tile has more than 50,000 rows for this range, the most one export can hold. Choose a shorter range or a filter and try again." The export of a data source's tile is never cut off silently: a file you get always holds every row you may see.

## Open the file in Excel

The files are UTF-8 CSV with the marker Excel needs, so names with accents read correctly when you open the file by double-clicking it.

Text that starts with `=`, `+`, `-` or `@` gets an apostrophe in front of it, for example `'+1 555 0100`. That stops a spreadsheet from running text from a form as a formula; it's not part of the data. Negative numbers aren't changed.

### Related pages

- [Views › Rows](views.md#rows)
- [Walkthrough: form submissions](walkthrough-form-submissions.md)
- [Permissions](permissions.md)
