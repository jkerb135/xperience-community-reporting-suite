---
title: Dashboards
parent: Marketers
nav_order: 10
---

# Dashboards

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Find, create, rename, move, clone, reset, print and delete dashboards in the **Dashboards** application. There are no personal dashboards. A dashboard is either shared with everyone who has access to the application, or belongs to a workspace and is seen only by the people of that workspace. Someone with **Update** and **Manage access** can also restrict it to chosen roles and users on its **General** page ([Views of a dashboard](dashboard-views.md#who-can-see-this)). A change one editor makes is what everyone sees next.

## Open the Dashboards application

1. In the Xperience administration, open the application menu and choose **Digital marketing › Dashboards**.
2. The application opens on the list of dashboards.

If **Dashboards** isn't in the menu, your role doesn't have the application's **View** permission. Ask an administrator ([Permissions › Give a role access to dashboards](permissions.md#give-a-role-access-to-dashboards)).

![The list of dashboards with their type, tiles, default range and last modified date; Marketing overview is marked System](assets/images/dashboards/dashboard-list.png)

The list shows, for each dashboard:

| Column | Shows |
|---|---|
| Name | This column shows the dashboard's name. |
| Type | This column says **System** for a dashboard that comes with the site's code, such as **Marketing overview**, and is empty for others. It shows only when the list holds a system dashboard. |
| Tiles | This column counts the dashboard's tiles. Only people with the **Update** permission see it, because the number includes tiles hidden from other people. |
| Default range | This column shows the date range the dashboard opens with: 7, 30 or 90 days. |
| Last modified | This column shows when the dashboard or one of its tiles was last changed. |

### Switch between workspaces

If you can view workspaces, a switcher at the top of the page lists them. **All dashboards**, the first choice, shows every dashboard you can open. A workspace shows only the dashboards that belong to it, and new dashboards go there. Switching while a dashboard is open takes you back to the list.

Content hub and Forms remember the same choice: after you pick a workspace here, they open on it too. After **All dashboards** they open on your first workspace.

The list leaves out the dashboards of workspaces you can't view, and those restricted to roles and users you aren't among. If a dashboard you expect is missing, or its link says "This dashboard no longer exists", ask an administrator whether it belongs to such a workspace or is restricted ([Permissions › Keep a dashboard to one workspace](permissions.md#keep-a-dashboard-to-one-workspace)).

## Find a dashboard

1. Type part of the name in the list's search box and press Enter.
2. Click a column header to sort by it; click again to reverse the order.
3. Click a dashboard's row to open it.

An open dashboard can have a menu on the right: **Dashboard** shows the tiles. **General** has its name, default range, [extra filters](#add-extra-filters), [hidden filters](#hide-filters) and [who can see it](dashboard-views.md#choose-who-can-see-it), and shows only if you have **Update** and see the whole dashboard. **Subscriptions** shows to everyone who can open the dashboard when [email reports](email-reports.md) are on. Without **General** and **Subscriptions** there is no menu.

If you have **Update**, **Create** or **Delete** but see only a view of a dashboard, its **Edit**, **Move**, **Clone**, **Reset to original** and **Delete** actions in the list are disabled, with the tooltip "You can see only a view of this dashboard, so you can't change it." ([Views of a dashboard › Edit rights](dashboard-views.md#edit-rights)).

The list pages at 25 dashboards; use the paging below the list to see more.

### The first dashboard

The library creates one dashboard, **Marketing overview** (unless a developer [turned it off](getting-started.md#options)), with four tiles built from the [data sources that come with the library](built-in-data-sources.md). Only administrators see it until someone chooses roles and users on its **General** page:

| Tile | View |
|---|---|
| New contacts | [Number](views.md#number), compared with the previous period |
| Activities by type | [Line](views.md#line-split-by-a-dimension) by day, split into the top 5 activity types and Other |
| Submissions by form | [Bar](views.md#bar) |
| Top pages | [Table](views.md#table) of page visits by page, top 50 |

![The Marketing overview dashboard with its first four tiles](assets/images/reading-a-dashboard/date-range.png)

It is a system dashboard: change it as you like, or [reset it to the original](#reset-a-dashboard-to-the-original), but you can't delete it. If it is missing when the site starts, the library creates it again, also on a site where someone deleted it earlier. If a developer turns it off, it isn't created, and one that exists becomes an ordinary dashboard that can be deleted.

## Create a dashboard

You need the application's **Create** permission.

1. Pick the workspace in the switcher. A new dashboard belongs to that workspace. Under **All dashboards** it is shared.
2. In the list, select **New dashboard**.
3. Enter a **Name**, up to 200 characters.
4. Choose the **Default range**: 7, 30 or 90 days. New dashboards default to 30 days.
5. With **Manage access**, choose who can see it under **Access to the whole dashboard**. It starts as **Only these roles and users**, with you chosen. Administrators aren't listed, because they always see everything, so for an administrator it starts with nobody chosen. Without **Manage access**, only you and administrators can see the new dashboard ([Views of a dashboard › Who can see this](dashboard-views.md#who-can-see-this)).
6. Save.

![The New dashboard form with a name, the default range and Only these roles and users chosen under Who can see this](assets/images/dashboards/create-dashboard.png)

Whoever can open a dashboard sees the same totals as everyone else, so share it with people who may know them ([Views of a dashboard › Recommended setup](dashboard-views.md#recommended-setup-a-report-for-each-audience)).

The new dashboard opens empty, with the message "This dashboard has no tiles yet" and an **Add tile** button in the middle of the page. Continue with [Building a dashboard](building-a-dashboard.md).

The default range is only the range the dashboard opens with. Anyone reading it can switch to another range ([Reading a dashboard › Change the date range](reading-a-dashboard.md#change-the-date-range)); that choice isn't saved on the dashboard.

## Change a dashboard's name or default range

You need the application's **Update** permission.

1. Open the dashboard and select **General** in the menu on the right, or select the **Edit** action (pencil) on the dashboard's row in the list.
2. Change the **Name** or the **Default range**.
3. Save.

The change applies to everyone who opens the dashboard from then on. Tiles, their views and their layout don't change.

## Add extra filters

Let readers of one dashboard filter it by a field it doesn't filter by yet, such as the order status or the content type. No developer is needed for the fields of the [data sources that come with the library](built-in-data-sources.md#add-extra-filters). You need the application's **Update** permission.

1. Add the tiles that use the data, and save the dashboard.
2. Open the dashboard and select **General** in the menu on the right.
3. Under **Extra filters**, above **Hidden filters**, choose the fields. The field is empty (**None**) by default.
4. Save.

![The open Extra filters field with Activity type and Order status selected, and Page, Payment method, Referring site and Shipping method to choose](assets/images/dashboards/extra-filters.png)

The field lists what the data sources of the dashboard's saved tiles offer, and the filters already added. The **New dashboard** form doesn't have it, because a new dashboard has no tiles. A filter that every tile's data source already has, such as **Country**, **State**, **Channel** or **Form**, is there without adding it.

The change applies when you select **Save** on **General**. It isn't part of the dashboard's unsaved changes, so **Revert to published** in edit mode doesn't undo it. It affects this dashboard only; on other dashboards nothing changes, charts included.

An added filter works like any other:

- The **Filters** panel offers it, and selecting a bar or slice of its field [sets it](reading-a-dashboard.md#filter-by-selecting-a-chart-item).
- A view can [open with its values or lock it to them](dashboard-views.md#filters-in-a-view).
- A tile can [ignore it or have fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values).
- You can [hide it](#hide-filters).
- Emails and exports follow it.

A tile whose data source doesn't offer the filter isn't narrowed, and says [Not filtered by](reading-a-dashboard.md#not-filtered-by) and the filter's name. Data sources that offer the same filter share it: **Order status** narrows both **Orders** and **Products sold** tiles.

### The choices of an added filter

The choices are the values in the data of the dashboard's saved tiles that you can see, over all dates, not only the dashboard's date range. A data source a developer wrote that reads only the range it is asked for gives the values of the longest range a dashboard can have, ending today.

- **(none)** comes last and stands for records without a value.
- A list holds at most 1,000 values, those with the largest numbers ([Known limitations](known-limitations.md#extra-filters)).
- Values with the same name have the stored value added in parentheses.
- A developer's [limit](filters.md#limit-what-a-person-may-see) on another filter of the data source applies to the choices. A view's lock and the values you chose in other filters don't.
- The list is kept as long as the data source keeps its results ([Caching and limits](caching-and-limits.md#the-result-cache)), so a new value can show some minutes later.
- If a data source's values can't be read, the dashboard still opens without them, and the event log has a warning with the code `CHOICES_FAILED`. Reading the choices of all added filters together has the time one tile may take. When it runs out, the values of the data sources not yet read are missing too, unless they are still cached.

The choices aren't a permission: everyone who can open the dashboard may read them.

### Remove an extra filter

Take it out of **Extra filters** and save. It also leaves **Hidden filters**. The save is refused while a saved view sets the filter, or a saved tile has fixed values for it, and the message names the view or tile. Change that first, so that no one's numbers widen without them noticing.

If a filter no longer exists, for example because a developer removed the field, the dashboard still opens and the filter narrows nothing. A view that sets it shows the filter as "(removed)" after its name, or after its identifier when no data source offers it anymore.

## Hide filters

Take a filter off a dashboard when its readers shouldn't narrow the figures by it, for example because it only fits one of the tiles. To change what a single tile does, use its [ignored filters or fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) instead. You need the application's **Update** permission.

1. Open the dashboard and select **General** in the menu on the right.
2. Under **Hidden filters**, choose the filters to hide. The field is empty (**None**) by default.
3. Save.

![The dashboard's General settings with Order status and Activity type under Extra filters and Channel under Hidden filters](assets/images/dashboards/hidden-filters.png)

The field lists the filters that a saved tile of the dashboard reads, and those already hidden. To hide the filter of a tile you just added, save the dashboard first. The **New dashboard** form doesn't have the field, because a new dashboard has no tiles.

The change applies when you select **Save** on **General**. It isn't part of the dashboard's unsaved changes, so **Revert to published** in edit mode doesn't undo it.

Hiding a filter has these effects:

- The **Filters** panel doesn't offer it, to anyone or in any view.
- Tiles show every value, as with **All**, also on a page that was already open with a value chosen, except in a view that [locks the filter](dashboard-views.md#filters-in-a-view), and on tiles with [fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) for it.
- Dashboard emails ignore the values a subscription saved for it, and don't name it unless the reader's view locks it. The subscription keeps them, so they apply again when you show the filter.

Hiding a filter doesn't restrict what people can see: apart from a view's lock, a tile's fixed values and a developer's [limit](filters.md#limit-what-a-person-may-see), the tiles include all of its values.

[Clone](#clone-a-dashboard) copies the hidden filters. Dashboards saved through the MCP server or AIRA keep theirs, and a [provisioned](provisioning-dashboards.md) dashboard definition doesn't include them. It can include [extra filters](provisioning-dashboards.md#define-and-create-a-dashboard).

## Move a dashboard to another workspace

You need the application's **Update** permission.

1. In the list, select the **Move** action (page with an arrow) on the dashboard's row.
2. Choose the **Workspace**, or **Shared**. The drop-down offers the workspaces you can view.
3. Select **Move**.

Moving a dashboard set to **Everyone with View** into a workspace hides it from everyone who can't view that workspace. Moving it to **Shared** shows it to everyone who can open Dashboards. For a dashboard set to **Only these roles and users**, the chosen people see it in any workspace.

## Clone a dashboard

You need the application's **Create** permission, and must see the whole dashboard ([Edit rights](dashboard-views.md#edit-rights)).

1. In the list, select the **Clone** action (page) on the dashboard's row.
2. Enter a **Name**, or leave it empty to use the dashboard's name followed by "(copy)", cut to 200 characters.
3. Choose the **Workspace**, or **Shared**. The drop-down offers the workspaces you can view.
4. Select **Clone**.

![The Clone dashboard dialog with an empty name and the workspace Shared](assets/images/dashboards/clone.png)

The list reloads with the message "Dashboard cloned." The copy is made from the saved dashboard and takes over the following:

- It gets every tile, with its data source or widget, title, description, view, settings, ignored filters and fixed values, place and size.
- It opens with the same default range.
- It has the same extra filters and hidden filters.
- The same people can open it: **Everyone with View**, or only the same roles and users.
- It gets the views, with their names, order, layouts, filter settings and people.

It doesn't get the email subscriptions, so nobody gets a second email they didn't ask for, or anyone's unsaved changes. Kentico makes it a code name of its own from its name.

Changing who can see the copy, on its **General** page, needs **Update** and **Manage access** ([Views of a dashboard](dashboard-views.md#who-can-see-this)). If saving the copy fails, no part of it is left.

## Print a dashboard

Anyone who can open a dashboard can print it or save it as a PDF.

1. Open the dashboard, and choose the view, date range and filters you want on paper.
2. Select **Print**, next to **Filter** at the right of the filter bar. A dashboard without filters has **Print** too.
3. Wait while **Preparing to print…** shows. The page waits until every tile has loaded, failed or found no data, for at most 30 seconds, after which it prints what has loaded. It then gives the charts a few seconds to draw and opens the browser's print dialog.
4. Print, or choose **Save as PDF** in the dialog for a PDF file.

Closing the dialog returns you to the dashboard. **Print** isn't shown in edit mode, so unsaved changes are never printed.

![The printed Store performance dashboard: its name, the date range and print time, and the first two rows of tiles](assets/images/dashboards/print.png)

The printout shows the dashboard as you see it: the same view, tiles, date range and filters. Printing reads nothing new from the server. It leaves out the Kentico menu, AIRA and the tiles' buttons. Under the dashboard's name, a header describes what was printed:

- The view is named if the dashboard has [views](dashboard-views.md).
- The date range and the previous period are written out.
- Every filter that is set is listed with its label and every chosen value.
- If any tiles couldn't load, the printout says how many.
- The time of printing is shown. The printout doesn't say who printed it.

On paper:

- Tiles print in reading order, row by row and left to right, and keep their share of the width.
- No tile is split across pages, except tables and [texts](building-a-dashboard.md#add-a-text). A text tile grows to show all of its text. A table prints all its loaded rows, at most 500, and continues over pages with its header row repeated. Wide tables wrap their cells, and their tile can print wider than on screen when the words need more room.
- A chart switched to [Show as table](reading-a-dashboard.md#see-a-charts-numbers-as-a-table) prints as its table, and can continue over pages like other tables.
- Pages are landscape. Chrome and Edge don't offer portrait, because the page asks for landscape.

To get the numbers as a file instead, see [Exporting](exporting.md).

## Delete a dashboard

You need the application's **Delete** permission.

You can't delete a system dashboard. Its **Delete** action is disabled, with the tooltip "Installed by the site's code. It can't be deleted."

1. In the list, open **More actions** (three dots) on the dashboard's row and select **Delete** (bin).
2. Confirm.

The dashboard and all its tiles are deleted, for everyone. The data the tiles showed isn't touched: a tile only reads data, it never stores any.

## Reset a dashboard to the original

A system dashboard can be put back to the way the site's code defines it, for example after experiments, or to get a newer version after an update. You need the application's **Update** permission, and must see the whole dashboard ([Edit rights](dashboard-views.md#edit-rights)).

1. In the list, open **More actions** (three dots) on the dashboard's row and select **Reset to original**. Only system dashboards have this action.
2. Confirm "Reset this dashboard to the original?".

The message "Dashboard reset." confirms it. If you see "The dashboard couldn't be reset. The event log says why.", ask a developer.

- **Put back:** The reset restores the name, default range and tiles from the definition in code. Changes people made to them are lost, for everyone. Extra filters that the definition adds are added again.
- **Kept:** The reset leaves the workspace, who can see the dashboard, the extra filters people added, the hidden filters, email subscriptions and views as they are. A tile with the same data source and title keeps its place in views. Views lose the tiles that no longer exist.

If an editor has unsaved changes and the reset changed tiles or views, **Save** asks them "Someone else saved this dashboard" ([When someone else saved first](building-a-dashboard.md#when-someone-else-saved-first)).

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Building a dashboard](building-a-dashboard.md)
- [Exporting](exporting.md)
- [Permissions](permissions.md)
