---
title: Screenshot manifest
nav_exclude: true
search_exclude: true
---

# Screenshot manifest

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

The screenshots in the guides, with the state to set up on the example site before taking each one again.

A capture that shows a dashboard's header row has **Edit dashboard**, or the **Save** split button, top right level with the breadcrumbs, and no **Done**, **Cancel** or toolbar **Add tile** button. In edit mode no **New view** or **Who can see this** button shows above the tiles. Leave no unsaved changes behind after a capture.

Outdated, to take again with the state in its row:

- `customer-data-platform/add-tile-profiles.png`: the heading **Custom** is now **Widgets**, with a **Text** card under it.

Common setup, unless a row says otherwise:

- Example site, launch profile `DancingGoat` (`xbyk_reporting`, Customer Data Platform off), signed in as `administrator`.
- Dashboard **Marketing overview** as described in [Dashboards › The first dashboard](dashboards.md#the-first-dashboard): **New contacts** (Number, compared with the previous period), **Activities by type** (Line split by activity type), **Submissions by form** (Bar), **Top pages** (Table), plus one added tile **New contacts by week** (**Contacts**, Line, grain Week).
- Range **30 days**, filters at **All**.
- Browser window 1,440 pixels wide, 100 % zoom, light theme. A tile is cut out of the page; a page is shown whole.
- Saved as PNG under `docs/assets/images/<page>/`.

## Taken

| File | Page › section | State to set up |
|---|---|---|
| `assets/images/dashboards/dashboard-list.png` | Dashboards › Open the Dashboards application | **Dashboards** listing with the system dashboard **Marketing overview** (**Type** says **System**), **Form submissions detail**, **Store performance** and **Store revenue by status**; the row actions **Edit**, **Move**, **Clone** and **More actions**, no menu open. Window 1,440 x 900. License bar hidden, and the rows of test dashboards and of a second, ordinary **Marketing overview** hidden in the page (injected script, for the picture only). The README uses it too |
| `assets/images/readme/dashboard.png` | README › Overview | **Store performance**, range **90 days**, filters at **All**, not in edit mode. Window 1,440 x 1,300 at 2x scale, license bar hidden, cropped from the title to the end of **Orders by status** and **Shipping methods** (2,368 x 1,592 px from x 200, y 168). Made-up sample data |
| `assets/images/dashboards/create-dashboard.png` | Dashboards › Create a dashboard | **New dashboard** form with a name typed, not saved; **Access to the whole dashboard** as it starts, **Only these roles and users** |
| `assets/images/dashboards/clone.png` | Dashboards › Clone a dashboard | **Dashboards** listing, **Clone** on **Form submissions detail**; **Name** empty, **Workspace** **Shared**, not cloned. The dialog only, cut out with a 12 px margin |
| `assets/images/dashboards/print.png` | Dashboards › Print a dashboard | **Store performance**, range **90 days**, no filters set; **Print** selected, with `window.print` replaced so no dialog opens, then print media emulated. Window 984 pixels wide, 12 px padding around the print layout, the header and first two rows of tiles (742 px high) |
| `assets/images/dashboards/extra-filters.png` | Dashboards › Add extra filters | The same dashboard with tiles of **Orders**, **Products sold**, **Contacts** and **Activities**; **Extra filters** open with **Order status** and **Activity type** saved. License bar hidden. From the label to the end of the list |
| `assets/images/dashboards/hidden-filters.png` | Dashboards › Hide filters | **General** of a temporary dashboard **Store orders** with **Order status** and **Activity type** saved under **Extra filters**; **Channel** chosen under **Hidden filters**, not saved. License bar hidden. The top of the form card only, from **Name** to the text under **Hidden filters**, with a 12 px margin at the top and sides |
| `assets/images/reading-a-dashboard/date-range.png` | Reading a dashboard › Change the date range | **Marketing overview**, range **30 days** |
| `assets/images/reading-a-dashboard/custom-range.png` | Reading a dashboard › Change the date range | **Custom** selected and the calendar open |
| `assets/images/reading-a-dashboard/filter-bar.png` | Reading a dashboard › Filter the whole dashboard | **Store performance**, range **90 days**; **Filter** selected, **Bank transfer** chosen under **Payment method** and the list left open. Not applied |
| `assets/images/reading-a-dashboard/applied-filters.png` | Reading a dashboard › Applied filters | The system dashboard **Marketing overview**, range **30 days**, with **Germany** and **United Kingdom** under **Country** and **Dancing Goat Pages** under **Channel** applied, so the bar shows **Clear all**, **Save as view** and a tag with "(+1)". The whole window at 1,440 x 1,000, with the editors' warning hidden. License bar hidden. The README uses it too |
| `assets/images/reading-a-dashboard/chart-link.png` | Reading a dashboard › Filter by selecting a chart item | **Marketing overview**, filters at **All**; the pointer on the first bar (USA) of **New contacts by country**, so its tooltip shows. The tile cut out with a 12 px margin |
| `assets/images/reading-a-dashboard/not-filtered-by.png` | Reading a dashboard › Not filtered by | **Store performance**, range **90 days**, with **Bank transfer** under **Payment method** applied; the pointer on **1 filter not applied** of **Carts and orders**, so its list shows. The tile cut out with a 12 px margin |
| `assets/images/reading-a-dashboard/show-as-table.png` | Reading a dashboard › See a chart's numbers as a table | **New contacts by week** switched to **Show as table** |
| `assets/images/reading-a-dashboard/small-screen.png` | Reading a dashboard › On a small screen | **Marketing overview**, window 390 pixels wide |
| `assets/images/dashboard-views/new-view.png` | Views of a dashboard › intro | Dashboard **Store performance** in edit mode, **New view** open: name **Sales**, tiles **Revenue** and **Average order**, **Only these roles and users**, role **Dashboards viewer**, lists closed. The panel only, cut out at its edges, with **Payment method** closed under **Filter configuration**; window 1,440 x 1,150, license bar hidden. Not applied |
| `assets/images/dashboard-views/view-chosen.png` | Views of a dashboard › Arrange a view | **Form submissions detail** in edit mode with an unsaved view **Sales** (tiles **Submissions by country** and **Monthly submissions**) chosen in the **View** drop-down; **View settings** shows. Window 1,440 x 900. The license bar and the editors' warning are hidden. Afterward **Revert to published** |
| `assets/images/dashboard-views/in-no-view.png` | Views of a dashboard › Tiles in no view | **Form submissions detail** with a saved view **Open view** (tiles **Latest Contact Us submissions** and **Submissions by country**), in edit mode on **Whole dashboard**: **Monthly submissions** says **In no view**. Window 1,440 x 1,150. The license bar and the editors' warning are hidden. Afterward delete the view and save |
| `assets/images/dashboard-views/access-on-general.png` | Views of a dashboard › Choose who can see it | **Store performance** › **General** with **Only these roles and users** and the role **Dashboards viewer** under **Access to the whole dashboard**, not saved. License bar hidden. The form card only, cut out with a 12 px margin; window 1,440 x 1,400 |
| `assets/images/building-a-dashboard/edit-mode-header.png` | Building a dashboard › Edit mode | **Edit dashboard** selected, page not scrolled. The header row only, cut out: breadcrumbs and **Save** with its drop-down arrow; no unsaved changes yet |
| `assets/images/building-a-dashboard/unsaved-changes.png` | Building a dashboard › Leave without saving | A change applied in edit mode (for example a new title in **Properties**), the page left and the dashboard opened again. The dashboard title and the bar "You have changes from … that aren't saved", cut out. Discard the changes afterward |
| `assets/images/building-a-dashboard/edit-mode.png` | Building a dashboard › Edit mode | **Edit dashboard** selected, page scrolled until **New contacts** is at the top, past the title and any warning bar; pointer over an empty part of **Submissions by form**, so its bar (white icons on purple) shows |
| `assets/images/building-a-dashboard/add-tile-dialog.png` | Building a dashboard › Add a tile | Edit mode; **Add tile** (the strip below the tiles) selected, dialog open. **Save** shows in the header behind it. Window 1,440 x 1,000. License bar hidden. Close the dialog without adding a tile. The README uses it too |
| `assets/images/building-a-dashboard/properties-panel.png` | Building a dashboard › Set a tile's properties | **Marketing overview**, its **New contacts by country** tile's page opened by its address, so nothing is edited. The side panel only, cut out; window 1,440 x 1,000. Not applied |
| `assets/images/building-a-dashboard/filter-configuration.png` | Building a dashboard › Keep a tile out of a filter or fix its values | An **Activities** tile's page opened by its address, so nothing is edited; **Country** open with **Always use chosen values** and **Germany**, the other filters closed. Only the part of the side panel from **Filter configuration** on, cut out. Not applied |
| `assets/images/building-a-dashboard/data-source-settings.png` | Building a dashboard › Set the data source's own settings | **Properties** of the **Contact Us submissions by week** tile (**Form submissions**, Line) in edit mode, panel scrolled to the end; **Forms** list open with **Contact Us** chosen. The whole window with the panel. Not applied |
| `assets/images/building-a-dashboard/validation-messages.png` | Building a dashboard › Validation messages | **Properties** of **Revenue** (**Orders**); **Only large orders** checked, a number typed in **Minimum grand total** and deleted again. The side panel only, cut out at its edges; browser window 1,480 pixels high so the panel fits |
| `assets/images/building-a-dashboard/resize-with-mouse.png` | Building a dashboard › Move and resize tiles with the mouse | Edit mode; dragging the corner of **Submissions by form**, mouse held down; bar with white icons |
| `assets/images/building-a-dashboard/move-with-mouse.png` | Building a dashboard › Move and resize tiles with the mouse | Edit mode; dragging **Top pages** up and to the left, mouse held down; Escape before releasing |
| `assets/images/views/number.png` | Views › Number | **New contacts** tile, compared with the previous period, properties closed |
| `assets/images/views/line.png` | Views › Line | **New contacts by week**, range 90 days |
| `assets/images/views/line-split.png` | Views › Line split by a dimension | **Activities by type**, range **90 days** |
| `assets/images/views/bar.png` | Views › Bar | **Submissions by form** |
| `assets/images/views/column.png` | Views › Column | A **Store** dashboard's **New contacts by week** tile (**Contacts**, Column, by week), range **90 days**. The tile only, with a 12 px margin |
| `assets/images/views/column-split.png` | Views › Split bars and columns | A **Store** dashboard's **Orders by month and status** tile (**Orders**, Column, grain **Month**, split by **Status**, **Stacked**), range **90 days**. The tile only, with its legend |
| `assets/images/views/column-stacked-100.png` | Views › Split bars and columns | A **Store** dashboard's **Share of each status by month** tile (the same fields with **Arrange as** **Stacked to 100%**), range **90 days**; the pointer on the November **Fulfilled** part, so its tooltip shows the value and share. The tile only. The README uses it too |
| `assets/images/views/donut.png` | Views › Donut | **Submissions by form** switched to Donut |
| `assets/images/views/map.png` | Views › Map | **Marketing overview**, **New contacts by country** switched to **Map**, filters at **All**, range **30 days**. The tile only |
| `assets/images/views/funnel.png` | Custom widgets › Map and funnel | **Marketing overview**, **Coffee sampler funnel** with **Show conversion rates** unchecked, range **30 days**. The tile only |
| `assets/images/views/table.png` | Views › Table | **Top pages**: Table grouped by page, two measures, sorted by the first |
| `assets/images/views/rows.png` | Views › Rows | **Contact Us submissions**: **Form submissions**, Rows, form **Contact Us**, **Sort** **Submitted**, **Descending**, **Top N** 100, range **90 days**. The tile only, with a 12 px margin |
| `assets/images/exporting/export-button.png` | Exporting › Export a tile | Pointer over **Submissions by form** |
| `assets/images/walkthrough-form-submissions/by-week.png` | Walkthrough › Count one form's submissions by week | **Contact Us submissions by week**, range **90 days** |
| `assets/images/walkthrough-form-submissions/export.png` | Walkthrough › Export the submissions to Excel | A **Store** dashboard with the rows tile of [Views › Rows](views.md#rows), range **90 days**, window 1,440 x 900, scrolled so the tile is near the bottom; **Export CSV** selected, after the download |
| `assets/images/tile-messages/could-not-load.png` | Tile messages › This tile couldn't load | The **Slow sample** widget after its time limit |
| `assets/images/tile-messages/hidden-from-you.png` | Tile messages › Hidden from you; Building a dashboard › Tiles hidden from you | Signed in with a role that has **View** and **Update** but not **Marketing data**; **Edit dashboard** selected; pointer over **New contacts**. Cut out the tile, with its bar |
| `assets/images/tile-messages/no-access.png` | Tile messages › You can't see this tile's data | A **Content by status** tile in edit mode, showing the lock and "You can't see this tile's data" for an editor who lacks access to something it reads. Cropped to the tile (588 x 480 px, 1x) from a capture of a restricted editor's dashboard |
| `assets/images/tile-messages/no-data.png` | Tile messages › No data for this range | A **Custom activities** tile in a range without any |
| `assets/images/tile-messages/configure-this-tile.png` | Tile messages › Configure this tile | An **Orders** tile without a view; signed in as an editor |
| `assets/images/tile-messages/not-available.png` | Tile messages › Not available with this site's marketing setup | Customer Data Platform on; a **Custom activities** tile |
| `assets/images/tile-messages/no-longer-available.png` | Tile messages › This data source is no longer available | A tile whose data source is no longer registered; signed in as an editor |
| `assets/images/customer-data-platform/add-tile-profiles.png` | Customer Data Platform › What isn't available | Customer Data Platform on; **Add tile** open |
| `assets/images/permissions/role-permissions.png` | Permissions › Give a role access to dashboards | **Role management**, a role with **View**, **Export** and **Marketing data**; the permission list open |
| `assets/images/permissions/missing-access.png` | Permissions › See who can't view a dashboard's tiles | As an administrator, on **Marketing overview**, whose **Coffee sampler funnel** tile needs the **Coffee sampler data** permission that a user who can open it lacks: the warning bar with both messages (hidden tiles, and totals of data they can't view) and its **View issues** button, cut out |
| `assets/images/built-in-data-sources/pages.png` | Data sources that come with the library › Compare specific pages | **Properties** of an **Activities** tile; type **Page visit**, pages **Home** and **Coffee samples**; tile titled **Visits by page**; panel scrolled to the end, cut out |
| `assets/images/built-in-data-sources/visits-by-page.png` | Data sources that come with the library › Compare specific pages | The same tile, range **90 days** |
| `assets/images/built-in-data-sources/filters.png` | Data sources that come with the library › Filter by country, state, channel or form | **Marketing overview**; **Filter** selected, **Germany** chosen under **Country** and **Dancing Goat Pages** under **Channel**, **Form** at **All**, lists closed, not applied. Window 1,440 x 700. The side panel only, cut out with a 12 px margin |
| `assets/images/built-in-data-sources/form-filter.png` | Data sources that come with the library › Filter by country, state, channel or form | **Marketing overview**; **Filter** selected, the three forms chosen under **Form**, list closed, not applied. Window 1,440 x 700. The side panel only, cut out with a 12 px margin |
| `assets/images/built-in-data-sources/store.png` | Data sources that come with the library › Ready-made tiles | A **Store** dashboard with 7 of the Store tiles, all but **Top customers** and **Orders by month and status**, not in edit mode, range 30 days. Window 1,440 x 1,500 at 2x scale, license bar hidden, cropped from the title to the last tile (x 100 to 1,285, y 100 to 1,292). Made-up sample customers |
| `assets/images/built-in-data-sources/store-settings.png` | Data sources that come with the library › Orders | The **Properties** panel of the **Order value** tile of a **Store** dashboard in edit mode, **Order statuses** set to **Fulfilled** and **Pending**, the menu closed (click the panel title). 2x scale, cropped to the Measure field down to the hint (from **Measure** to the text under **Order statuses**). Not applied: select Close, then Discard, then in the drop-down of **Save** select **Cancel**, or **Revert to published** and **Discard** |
| `assets/images/built-in-data-sources/email.png` | Data sources that come with the library › Emails | A dashboard named **Email** with four tiles, not in edit mode, range 30 days: **Emails sent** (line by day), **Open rate** and **Click rate** (numbers, compared) and **Email results** (table of Sent, Open rate, Click rate and Unsubscribed). Made-up data. Window 1,440 x 1,100 at 2x scale, license bar hidden, cropped from the title to the bottom of the table (x 100 to 1,285, y 100 to 1,005) |
| `assets/images/built-in-data-sources/content.png` | Data sources that come with the library › Content items | A dashboard named **Content overview** with the four tiles **New members**, **New members over time**, **Content by status** and **Recently modified content**, added from the **Add tile** dialog and saved. Not in edit mode, range 30 days, nothing unsaved. Window 1,440 x 1,800 at 2x scale, license bar hidden, cropped from the title to the bottom of the table (x 100 to 1,285, y 100 to 1,590). Only built-in users show under **Modified by** (the product cuts long names off) |
| `assets/images/example-site/emails-and-members.png` | Example site › Sample dashboards | The sample dashboard **Emails and members**, not in edit mode, range 90 days, after **Generate reporting sample data** (generated sample data). Window 1,440 x 1,300 at 2x scale, license bar hidden, cropped from the title to the bottom of the table (x 100 to 1,285, y 100 to 1,292) |
| `assets/images/data-source-settings/orders-settings.png` | Data source settings › Write the settings class | **Properties** of **Revenue**; **Only large orders** checked. The side panel only, cut out; window 1,480 pixels high |
| `assets/images/email-reports/add-subscription.png` | Dashboards by email › Get a dashboard by email | **Store performance**, **Subscriptions**; **Add subscription** open as an administrator, **Me** chosen under **Who gets it**, list closed, not saved |
| `assets/images/email-reports/subscriptions.png` | Dashboards by email › Subscribe your colleagues | The same page with three subscriptions |
| `assets/images/aira-agent/answer.png` | Asking AIRA about dashboards | AIRA open beside **Marketing overview**, after asking how many new contacts came last week, compared with the week before |
| `assets/images/aira-agent/approve.png` | Asking AIRA about dashboards › Create a dashboard | After asking for a dashboard with two tiles; before **Allow** |

## Not taken yet

The pages read well without these.

| File | Page › section | State to set up |
|---|---|---|
| `assets/images/exporting/row-limit.png` | Exporting › The row limit | `MaxExportRows` set low (for example 10) in `AddXperienceReporting`; export a Rows tile with more rows |
| `assets/images/exporting/excel.png` | Exporting › Open the file in Excel | The file of a Rows tile opened in Excel |
| `assets/images/permissions/export-audit.png` | Permissions › Audit of exports | After an export; **Event log** (with the export category let through) |
| `assets/images/deployment/ci-repository.png` | Deployment › Move dashboards between environments | Continuous integration on; after `--kxp-ci-store`, the repository folder in a file explorer or editor |
| `assets/images/troubleshooting/startup-error.png` | Troubleshooting › Startup errors | Example site started with `dotnet run` and a broken registration (for example a filter identifier in `Filters` that isn't registered). The exception is thrown in `Program.cs` before the web server starts, so there's no error page: capture the terminal |
| `assets/images/email-reports/email.png` | Dashboards by email › What the email shows | The email of **Store performance** after **Send me one now**, open in **Virtual Inbox** |
