---
title: Exporting
parent: Marketers
nav_order: 50
---

# Exporting

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Exporting isn't available in this prerelease yet. This page describes how it works once it's added.
{: .warning }

Download what a tile shows as a CSV file you can open in Excel or any spreadsheet. Export works while reading a dashboard and in edit mode. <!-- verify in WP-6b -->

## Export a tile

1. Point at the tile, or move the keyboard focus into it.
2. Select **Export CSV** (down arrow).
3. For a tile of totals the file downloads straight away, and a message confirms it, for example "Exported 12 rows."

The file holds the tile's data for the range and filters selected right now:

- **Number, Table:** the figures as the tile shows them.
- **Line, Bar, Donut:** the numbers of [Show as table](reading-a-dashboard.md#see-a-charts-numbers-as-a-table), not the picture.
- Column headers are the names you see on the tile, such as "Country" and "New contacts".
- The data is read again for the export, so it's current even if the tile was showing a result from a few minutes ago ([Caching and limits](caching-and-limits.md)).

The file is named after the dashboard, the tile and the range: `<dashboard>-<tile title>-<first day>-<last day>.csv`, for example `marketing-overview-contact-us-submissions-2026-11-21-2026-12-20.csv`.

The **Export CSV** button is only there for tiles you're allowed to export. Totals export with the same permission that lets you see the tile.

## Detail rows with personal data

A [Rows](views.md#rows) tile with personal data, such as the submissions of a contact form, needs one more permission to export: **Export personal data** ([Permissions › Personal data](permissions.md#personal-data)). Without it the tile has no **Export CSV** button. <!-- verify in WP-6b -->

With it, **Export CSV** first opens a confirmation:

1. The dialog **Export CSV** warns "This file contains personal data." and says which data, how many rows, from which tile and for which range, and the file name.
2. Select **Export** to download the file, or **Cancel** to leave without one.

The export contains every row for the range and filters, not only the rows the tile shows on screen, up to [the row limit](#the-row-limit). Store and share the file according to your organization's data protection policy. Every export is recorded in the event log with your user name, the dashboard, the tile, the range and the number of rows ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

## The row limit

An export holds at most 50,000 rows, unless a developer set another limit. <!-- verify in WP-6b -->

When the data has more rows than that, nothing is downloaded. The dialog **Too many rows to export** says how many rows there are and what the limit is, for example: "Newsletter subscription submissions has 62,418 rows for Dec 21, 2025 – Dec 20, 2026. You can export up to 50,000 rows at a time. Choose a shorter range and try again." Select **Close**, choose a shorter range or a narrower filter, and export again. The export is never cut off silently: a file you get always holds every row.

## Open the file in Excel

The files are UTF-8 CSV with the marker Excel needs, so names with accents read correctly when you open the file by double-clicking it.

A cell that starts with `=`, `+`, `-` or `@` gets an apostrophe in front of it, for example `'-5`. That stops a spreadsheet from treating text from a form as a formula; it's not part of the data.

### Related pages

- [Views › Rows](views.md#rows)
- [Walkthrough: form submissions](walkthrough-form-submissions.md)
- [Permissions](permissions.md)
