---
title: Screenshot manifest
nav_exclude: true
search_exclude: true
---

# Screenshot manifest

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Every screenshot the guides need, with the state to set up on the example site before taking it. Pages reference these files once they exist; until then this list is the only place they're named.

Common setup, unless a row says otherwise:

- Example site, launch profile `DancingGoat` (`xbyk_reporting`, Customer Data Platform off), signed in as `administrator`.
- Dashboard **Marketing overview** as described in [Dashboards › The first dashboard](dashboards.md#the-first-dashboard): **New contacts** (Number, compare on), **Activities by type** (Line split by activity type), **Submissions by form** (Bar), **Top pages** (Table), plus one added tile **New contacts by week** (**Contacts**, Line, grain Week).
- Range **30 days**, filters at **All**.
- Browser window 1,440 pixels wide, 100 % zoom, light theme.
- Saved as PNG under `docs/assets/images/<page>/`.

| # | File | Page › section (use case) | State to set up | Width | Must be visible |
|---|---|---|---|---|---|
| 1 | `assets/images/dashboards/application-menu.png` | Dashboards › Open the Dashboards application (M1) | Admin home; application menu open at **Digital marketing** | 1,440 | The **Dashboards** application in the menu |
| 2 | `assets/images/dashboards/dashboard-list.png` | Dashboards › Open the Dashboards application (M1) | **Dashboards** listing with **Marketing overview** and a second dashboard **Leads** | 1,440 | The listing with both dashboards, **New dashboard** button, the row **Edit** action |
| 3 | `assets/images/dashboards/create-dashboard.png` | Dashboards › Create a dashboard (M2) | **New dashboard** form; Name "Marketing overview", Default range **30 days** | 1,440 | Name field, **Default range** radio buttons (7, 30, 90 days), the save button |
| 4 | `assets/images/dashboards/edit-dashboard-settings.png` | Dashboards › Rename a dashboard or change its default range (M3) | **General** of **Marketing overview**; Default range changed to **90 days**, not yet saved | 1,440 | Name and Default range fields with the new value |
| 5 | `assets/images/dashboards/delete-dashboard.png` | Dashboards › Delete a dashboard (M3) | Listing; **Delete** on **Leads**; confirmation dialog open | 1,440 | The confirmation dialog naming **Leads** |
| 6 | `assets/images/reading-a-dashboard/date-range.png` | Reading a dashboard › Change the date range (M4) | **Marketing overview**, range **30 days** | 1,440 | The range control with **7 days**, **30 days**, **90 days**, custom, and the step buttons; the dates shown |
| 7 | `assets/images/reading-a-dashboard/custom-range.png` | Reading a dashboard › Change the date range (M4) | Custom range picker open, Nov 1 to Nov 30, 2026 selected | 1,440 | The calendar with the selected range |
| 8 | `assets/images/reading-a-dashboard/comparison.png` | Reading a dashboard › Read the comparison with the previous period (M4) | **New contacts** tile, compare on, with data in both periods | 1,440 | The figure, the change ("up ... vs previous period") and the previous value |
| 9 | `assets/images/reading-a-dashboard/filter-bar.png` | Reading a dashboard › Filter the whole dashboard (M5) | A country filter registered; **Marketing overview** with the filter set to one country | 1,440 | The **Filter (1)** button and the Filters panel with the selected value, and the tiles reloaded |
| 10 | `assets/images/reading-a-dashboard/not-filtered-by.png` | Reading a dashboard › Not filtered by (M5) | Same as 9; a tile whose data source doesn't read the country filter | 1,440 | The tile's "Not filtered by Country" note |
| 11 | `assets/images/reading-a-dashboard/show-as-table.png` | Reading a dashboard › See a chart's numbers as a table (M6) | **New contacts by week** switched to **Show as table** | 1,440 | The table of weeks and values in the tile, and the control to switch back |
| 12 | `assets/images/reading-a-dashboard/small-screen.png` | Reading a dashboard › On a small screen (M17) | **Marketing overview**, signed in as an editor | 390 | Tiles in one column; no **Edit dashboard** button |
| 13 | `assets/images/building-a-dashboard/edit-mode.png` | Building a dashboard › Edit mode (M7) | **Edit dashboard** selected; pointer over **Submissions by form** | 1,440 | **Done** and **Add tile**, dashed free cells, the hovered tile's purple bar (move handle, title, Properties, Export CSV, Remove) and resize corner |
| 14 | `assets/images/building-a-dashboard/add-tile-dialog.png` | Building a dashboard › Add a tile (M7) | Edit mode; **Add tile** open; Customer Data Platform off | 1,440 | **Search**, groups **Data sources** and **Custom widgets**, the cards with icons and descriptions |
| 15 | `assets/images/building-a-dashboard/add-tile-search.png` | Building a dashboard › Add a tile (M7) | **Add tile** with "form" typed in **Search** | 1,440 | Only the matching cards |
| 16 | `assets/images/building-a-dashboard/properties-dialog.png` | Building a dashboard › Set a tile's properties (M7) | New **Form submissions** tile; properties dialog open right after adding | 1,440 | **Title**, **View** with its help text, the view's fields, the settings heading, **Cancel** and **Apply** |
| 17 | `assets/images/building-a-dashboard/data-source-settings.png` | Building a dashboard › Set the data source's own settings (M9) | Properties of a **Form submissions** tile; **Form** drop-down open | 1,440 | The settings heading and the list of the site's forms |
| 18 | `assets/images/building-a-dashboard/visibility-condition.png` | Building a dashboard › Set the data source's own settings (M9) | Properties of an **Orders** tile (example registrations on); **Only large orders** checked | 1,440 | **Minimum grand total** shown under **Only large orders** |
| 19 | `assets/images/building-a-dashboard/validation-messages.png` | Building a dashboard › Validation messages (M9) | Properties of an **Orders** tile; **Only large orders** checked, **Minimum grand total** empty; **Apply** selected | 1,440 | "Enter the smallest grand total to count." under the field, focus on it, dialog still open |
| 20 | `assets/images/building-a-dashboard/resize-with-mouse.png` | Building a dashboard › Move and resize tiles with the mouse (M10) | Edit mode; dragging the resize corner of **New contacts by week**, mouse held down | 1,440 | The dashed outline and the size readout, for example "8 × 4" |
| 21 | `assets/images/building-a-dashboard/move-with-mouse.png` | Building a dashboard › Move and resize tiles with the mouse (M10) | Edit mode; dragging **Top pages** onto another tile, mouse held down | 1,440 | The dashed drop outline and the tile to be pushed down |
| 22 | `assets/images/building-a-dashboard/move-with-keyboard.png` | Building a dashboard › Move and resize tiles with the keyboard (M11) | Edit mode; focus on the move handle of **Submissions by form**; → pressed once | 1,440 | The focus ring on the handle, the keyboard hint above the grid |
| 23 | `assets/images/building-a-dashboard/remove-tile.png` | Building a dashboard › Remove a tile (M12) | Edit mode; **Remove** on **Top pages**; confirmation open | 1,440 | The confirmation with its destructive button |
| 24 | `assets/images/views/view-field.png` | Views › Choose a view (M8) | Properties of a **Contacts** tile; **View** drop-down open | 1,440 | The views offered and the help text under the field |
| 25 | `assets/images/views/number.png` | Views › Number (M8) | **New contacts** tile, compare on, properties closed | 1,440 | The figure and the comparison |
| 26 | `assets/images/views/line.png` | Views › Line (M8) | **New contacts by week**, range 90 days | 1,440 | Weekly points, the dashed partial first and last weeks, the note under the chart |
| 27 | `assets/images/views/line-split.png` | Views › Line split by a dimension (M8) | **Activities by type** switched to grain Week, range 90 days, more than 5 activity types with data | 1,440 | Five lines plus **Other**, and the legend |
| 28 | `assets/images/views/bar.png` | Views › Bar (M8) | **Submissions by form**, top 5, Other on, more than 5 forms with submissions | 1,440 | Bars largest first and the **Other** bar |
| 29 | `assets/images/views/donut.png` | Views › Donut (M8) | **Submissions by form** switched to Donut | 1,440 | The slices with values and shares, and the legend |
| 30 | `assets/images/views/table.png` | Views › Table (M8) | **Top pages**: Table grouped by page, two measures, sorted by the first | 1,440 | Group column, measure columns, the sort indicator |
| 31 | `assets/images/views/rows.png` | Views › Rows (M8) | **Form submissions** tile, Rows, form **Contact Us**, with submissions; user with **View personal data** | 1,440 | Date and form field columns |
| 32 | `assets/images/exporting/export-button.png` | Exporting › Export a tile (M13) | Pointer over **Submissions by form** | 1,440 | **Export CSV** on the tile's bar |
| 33 | `assets/images/exporting/personal-data-confirmation.png` | Exporting › Detail rows with personal data (M13) | Rows tile of **Contact Us**; **Export CSV** selected; user with **Export personal data** | 1,440 | The **Export CSV** dialog: the personal data warning, the row count, the file name, **Export** and **Cancel** |
| 34 | `assets/images/exporting/row-limit.png` | Exporting › The row limit (M13) | Export row limit set low (for example 10) in `AddXperienceReporting`; export a Rows tile with more rows | 1,440 | The **Too many rows to export** dialog with the count and the limit |
| 35 | `assets/images/exporting/excel.png` | Exporting › Open the file in Excel (M13) | The file from 33 opened in Excel | 1,440 | Headers and rows, names with accents read correctly |
| 36 | `assets/images/walkthrough-form-submissions/by-week.png` | Walkthrough › Count one form's submissions by week (M14) | Tile "Contact us submissions by week" as in the walkthrough, range 90 days | 1,440 | Weekly line of the **Contact Us** form |
| 37 | `assets/images/walkthrough-form-submissions/rows.png` | Walkthrough › See the submissions as rows (M14) | Tile "Contact us submissions", Rows, top 100, resized wide | 1,440 | The submissions with the form's fields |
| 38 | `assets/images/walkthrough-form-submissions/export.png` | Walkthrough › Export the submissions to Excel (M14) | **Export CSV** on the rows tile; confirmation open | 1,440 | The confirmation with the file name |
| 39 | `assets/images/tile-messages/loading.png` | Tile messages › Loading (M15) | A tile captured while loading (slow the network in the browser's developer tools) | 1,440 | The loading state |
| 40 | `assets/images/tile-messages/could-not-load.png` | Tile messages › This report couldn't be loaded. (M15) | A data source that throws (a test registration) on one tile | 1,440 | The error message on that tile, the other tiles loaded |
| 41 | `assets/images/tile-messages/no-permission.png` | Tile messages › You don't have permission to see this report. (M15) | Signed in as a role with **View** but not **Marketing data** | 1,440 | The message on the tiles of the shipped data sources |
| 42 | `assets/images/tile-messages/no-data.png` | Tile messages › No data for this range (M15) | **Orders** tile (example registrations on) on a range with no orders | 1,440 | The no-data message |
| 43 | `assets/images/tile-messages/configure-this-tile.png` | Tile messages › Configure this tile. (M15) | A **Form submissions** tile saved with no form chosen; signed in as an editor | 1,440 | "Configure this tile." on the tile |
| 44 | `assets/images/tile-messages/not-available.png` | Tile messages › Not available with this site's marketing setup. (M15) | Profile `DancingGoat (Customer Data Platform)`; a dashboard restored with a **Custom activities** tile | 1,440 | The message on that tile |
| 45 | `assets/images/tile-messages/no-longer-available.png` | Tile messages › This data source or widget is no longer available. (M15) | A tile whose data source registration was removed; signed in as an editor | 1,440 | The message and the identifier shown to editors |
| 46 | `assets/images/tile-messages/personal-data-refused.png` | Tile messages › You don't have permission to view personal data (M15) | Rows tile of **Contact Us**; signed in as a role without **View personal data** | 1,440 | The message on the tile |
| 47 | `assets/images/customer-data-platform/profiles.png` | Customer Data Platform › Profiles instead of contacts (M16) | Profile `DancingGoat (Customer Data Platform)`; **Marketing overview** | 1,440 | Tiles named and labeled with "profiles" |
| 48 | `assets/images/customer-data-platform/add-tile-profiles.png` | Customer Data Platform › What isn't available (M16) | Profile `DancingGoat (Customer Data Platform)`; **Add tile** open, example registrations on | 1,440 | **Profiles** and **Active profiles** cards; no **Custom activities** card |
| 49 | `assets/images/permissions/role-permissions.png` | Permissions › Give a role access to dashboards (A1) | **Role management**, role "Marketer", **Dashboards** application permissions | 1,440 | View, Create, Update, Delete, Marketing data, View personal data, Export personal data |
| 50 | `assets/images/permissions/personal-data-permissions.png` | Permissions › Personal data (A2) | Same as 49, with **View personal data** and **Export personal data** selected | 1,440 | Both permissions selected |
| 51 | `assets/images/permissions/custom-permission.png` | Permissions › Data source permissions (A3) | A page extender declaring a custom permission "Revenue data"; **Role management** of the Dashboards application | 1,440 | The custom permission next to the built-in ones |
| 52 | `assets/images/permissions/export-audit.png` | Permissions › Audit of exports (A4) | After the export of 33; **Event log** (with the export category let through) | 1,440 | The export entry: user, dashboard, tile, range, rows |
| 53 | `assets/images/deployment/ci-repository.png` | Deployment › Move dashboards between environments (A5) | Continuous integration on; after `--kxp-ci-store`, the repository folder in a file explorer or editor | 1,440 | The `xperiencereporting.dashboard` and `xperiencereporting.tile` folders with **Marketing overview**'s files |
| 54 | `assets/images/data-source-settings/orders-settings.png` | Data source settings › Write the settings class (D4) | Properties of an **Orders** tile (example registrations on); **Only large orders** checked | 1,440 | The **Orders** heading, **Order status** with "All statuses", **Payment methods** selector, **Only large orders**, **Minimum grand total** |
| 55 | `assets/images/developer-customer-data-platform/profiles-wording.png` | Customer Data Platform in code › Name it for each mode (D9) | Profile `DancingGoat (Customer Data Platform)`; **Add tile** open, example registrations on | 1,440 | The **Active profiles** card (the registration's `CustomerDataPlatformDisplayName`) |
| 56 | `assets/images/troubleshooting/startup-error.png` | Troubleshooting › Startup errors (D13) | Example site started with `dotnet run` and a broken registration (for example a filter identifier in `Filters` that isn't registered). The exception is thrown in `Program.cs` before the web server starts, so there's no error page: capture the terminal | 1,440 (terminal window) | The unhandled `InvalidOperationException` with "Report data source, widget and filter registrations are not valid:" and the problem line |
