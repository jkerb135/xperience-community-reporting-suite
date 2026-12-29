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

With the **Manage test traffic** permission, the list also has the **Test traffic** button, which opens the site's [test traffic rule](test-traffic.md).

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

An open dashboard can have a menu on the right: **Dashboard** shows the tiles. **General** has its name, default range and [who can see it](dashboard-views.md#choose-who-can-see-it), and shows only if you have **Update** and see the whole dashboard. **Subscriptions** shows to everyone who can open the dashboard when [email reports](email-reports.md) are on. Without **General** and **Subscriptions** there is no menu.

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

The new dashboard opens empty, with the message "This dashboard has no tiles yet" and an **Add tile** button in the middle of the page. It has no filters yet either. Add them in edit mode with the round **Manage filters** button at the bottom left ([Choose the filters](#choose-the-filters)). Until then, selecting a chart item still filters the other tiles. Continue with [Building a dashboard](building-a-dashboard.md).

The default range is only the range the dashboard opens with. Anyone reading it can switch to another range ([Reading a dashboard › Change the date range](reading-a-dashboard.md#change-the-date-range)); that choice isn't saved on the dashboard.

## Change a dashboard's name or default range

You need the application's **Update** permission.

1. Open the dashboard and select **General** in the menu on the right, or select the **Edit** action (pencil) on the dashboard's row in the list.
2. Change the **Name** or the **Default range**.
3. Save.

The change applies to everyone who opens the dashboard from then on. Tiles, their views and their layout don't change.

## Choose the filters

Each dashboard has one list of filters: the fields its readers can narrow the numbers by, such as the country, the form or the order status. A new dashboard starts without any, so you add only the ones its readers need. No developer is needed for the filters of the [data sources that come with the library](built-in-data-sources.md#filters-for-other-fields). You need the application's **Update** permission.

1. Open the dashboard and select **Edit dashboard**. If the dashboard has views, choose **Whole dashboard** under **View**.
2. Select **Manage filters**, the round purple button with a funnel at the bottom left of the dashboard. It stays in view while you scroll, and the number on it says how many filters the dashboard has. The panel **Filters of this dashboard** opens.
3. Under **Add filter**, choose a filter, and repeat this for each filter you need. The bin beside a filter removes it from the list. The **Filters** panel offers the filters to readers in the order you added them.
4. If the dashboard should open with certain values of a filter, choose them in the field under it, for example **Country opens with** ([Values the dashboard opens with](#values-the-dashboard-opens-with)). Otherwise leave the field at **All**.
5. Decide whether to leave **Filter by any chart item** selected ([Filter by any chart item](#filter-by-any-chart-item)).
6. Select **Apply**. The panel closes, and the dashboard shows the result at once.
7. Select **Save** in the header to give the filters to everyone.

![The panel Filters of this dashboard with the filters Order status, which opens with Pending, and Country, which opens with All, the tiles that use each one, the field Add filter and the selected checkbox Filter by any chart item](assets/images/dashboards/filters.png)

Under each filter, the panel names the tiles it changes, for example "Used by 2 of 3 tiles: Orders by status, Orders by country". A tile that [ignores the filter or has fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) for it isn't counted, because the choice of a reader doesn't change it. Tiles that you added but haven't saved yet are counted. The list belongs to the whole dashboard. When a view is chosen under **View**, the round button opens the [filters of that view](dashboard-views.md#filters-in-a-view) instead, so choose **Whole dashboard** first to change the list.

**Add filter** lists the filters that the dashboard's tiles use first. After them come the filters of the other data sources and widgets you may use, marked "(no tile uses it yet)". You can add one of those before you add its tile: the **Filters** panel doesn't offer it until a tile uses it. When two filters have the same name, for example one of the library and one that a developer wrote, the panel shows each filter's identifier in brackets after its name.

The filters are part of your unsaved changes, like the tiles. Readers, email reports, AIRA and the MCP server keep the old list until you select **Save**, and **Revert to published** in the drop-down of **Save** undoes your changes to it. The list belongs to this dashboard only.

Outside edit mode, the same round button is called **Filter** and opens the **Filters** panel, where everyone [chooses values for themselves](reading-a-dashboard.md#filter-the-whole-dashboard). So to try a filter as a reader does, leave edit mode first.

### Values the dashboard opens with

A dashboard can open with values already chosen, for example with the order status **Pending** for a team that follows up on open orders. Each filter in the panel **Filters of this dashboard** has a field for this, named after the filter, such as **Order status opens with**. Choose one or more values there, then select **Apply** and **Save**. While the field shows **All**, the filter starts without a value.

- The values are only a start. Every reader sees them under [Applied filters](reading-a-dashboard.md#applied-filters), and can choose others or clear them. A reader's choice isn't saved on the dashboard.
- The values apply to the whole dashboard and to every view that leaves the filter **Open**. A view can have values of its own, or [open with all values](dashboard-views.md#filters-in-a-view).
- A tile that [ignores the filter or has fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) for it doesn't follow them.
- [Emails](email-reports.md#what-the-email-shows) and [AIRA](aira-agent.md) use them too, and name them. In an email, values that the subscription saved come first.
- The field offers the values that you can choose. A value that is deleted later stays in the field as "(no longer available)" and matches nothing, so take it out.
- When you remove the filter from the list, its values go too.
- They aren't a permission, because everyone can clear them. To show people only a part of the data, [lock a view](dashboard-views.md#a-lock-is-not-a-permission) or have a developer add a [limit](filters.md#limit-what-a-person-may-see).

When you change the values of a filter, your own choice in it is reset, so that you see how the dashboard opens. Other readers who have the dashboard open keep what they chose until they clear it or close the browser tab.

### Add a filter from a tile

If you want to filter by something that a certain tile shows, you can start from that tile, without knowing which filters fit it.

1. In edit mode, point at the tile, or move the keyboard focus into it, and select **Add filter** (funnel) in its purple bar.
2. Choose one of the filters. The menu lists those that the tile can follow and the dashboard doesn't have yet.

The filter is added to the dashboard's list at once, so every tile that uses it follows it, not only the tile you started from. **Manage filters** at the end of the menu opens the panel. When the dashboard already has every filter the tile can follow, the button opens the panel instead of the menu. To set a filter for one tile only, use [**Filter configuration**](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) in the tile's properties.

A [text tile](building-a-dashboard.md#add-a-text) and a tile that is [hidden from you](building-a-dashboard.md#tiles-hidden-from-you) don't have the button.

A filter on the list works in all these places:

- The **Filters** panel offers it, and selecting a bar or slice of its field [sets it](reading-a-dashboard.md#filter-by-selecting-a-chart-item).
- A view can [open with its values, lock it to them, or leave it out](dashboard-views.md#filters-in-a-view).
- A tile can [ignore it or have fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values).
- Exports follow it, and people can choose its values for their [email subscription](email-reports.md).

A tile whose data source doesn't read the filter isn't narrowed, and says [Not filtered by](reading-a-dashboard.md#not-filtered-by) and the filter's name. Data sources that use the same filter share it: **Order status** narrows both **Orders** and **Products sold** tiles.

[Clone](#clone-a-dashboard) copies the list with the values the dashboard opens with. A dashboard that is replaced through the MCP server keeps its filters. A dashboard [created in code](provisioning-dashboards.md#define-and-create-a-dashboard) has the filters its definition names, and one that AIRA creates starts without any.

### Filter by any chart item

While **Filter by any chart item** is selected, selecting a bar, slice or line filters the other tiles by it, even when the dashboard doesn't have that filter. A new dashboard starts with it selected, so its charts work together before anyone sets up filters. A filter set that way shows under [Applied filters](reading-a-dashboard.md#applied-filters), where people can clear it. The **Filters** panel doesn't list it.

Clear the checkbox in the panel **Filters of this dashboard** when people should filter the dashboard only by the filters on the list, for example because a filter fits just one of the tiles. Then a chart item of any other field no longer filters, and the server ignores a value sent for such a filter. **Apply** refuses to turn it off while a view opens with values of a filter that isn't on the list, because the numbers of that view would change. Add the filter, or change the view first.

This setting and the list don't restrict what people can see. Tiles include all values, apart from a view's lock, a tile's fixed values and a developer's [limit](filters.md#limit-what-a-person-may-see).

### The choices of a filter

The choices of **Country**, **State**, **Channel** and **Form**, and of filters a developer registered, are lists of their own, such as every form of the site. For every other filter, the choices are the values in the data of the dashboard's tiles that you can see, over all dates, not only the dashboard's date range. In edit mode, these include the tiles you haven't saved yet. A data source a developer wrote that reads only the range it is asked for gives the values of the longest range a dashboard can have, ending today.

- **(none)** comes last and stands for records without a value.
- A list holds at most 1,000 values, those with the largest numbers ([Known limitations](known-limitations.md#choices-of-a-filter)).
- Values with the same name have the stored value added in parentheses.
- A developer's [limit](filters.md#limit-what-a-person-may-see) on another filter of the data source applies to the choices. A view's lock and the values you chose in other filters don't.
- The list is kept as long as the data source keeps its results ([Caching and limits](caching-and-limits.md#the-result-cache)), so a new value can show some minutes later.
- If a data source's values can't be read, the dashboard still opens without them, and the event log has a warning with the code `CHOICES_FAILED`. Reading the choices of all these filters together has the time one tile may take. When it runs out, the values of the data sources not yet read are missing too, unless they are still cached.

The choices aren't a permission: everyone who can open the dashboard may read them.

### Remove a filter

In edit mode, select **Manage filters**, select the bin beside the filter (**Remove**), and then select **Apply** and **Save**.

**Apply** is refused while a view sets the filter or a tile always uses values of it, and the message names the view or tile, for example "The filter Country can't be removed, because the view Germany sets it. Change the view first." This way, nobody's numbers change without them noticing. What counts is the dashboard as you are editing it, so you can change the view or tile and remove the filter before you save once. **Save** makes the same check again, because a view or tile can start to use the filter after you removed it.

Removing a filter has these effects:

- The **Filters** panel doesn't offer it, to anyone or in any view. While **Filter by any chart item** is selected, chart items still set it.
- To lock one view to a filter that other readers shouldn't choose, remove the filter from the list first, and then [lock it in the view](dashboard-views.md#filters-in-a-view). A lock works without the filter being on the list.
- Dashboard emails ignore the values a subscription saved for it, and don't name it unless the reader's view sets it. The subscription keeps the values, so they apply again when you add the filter back.

If a filter no longer exists, for example because a developer removed the field, the dashboard still opens and the filter narrows nothing. A view that sets it shows the filter as "(removed)" after its name, or after its identifier when no data source offers it anymore.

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
- It has the same filters, and the same setting of **Filter by any chart item**.
- The same people can open it: **Everyone with View**, or only the same roles and users.
- It gets the views, with their names, order, layouts, filter settings and people.

It doesn't get the email subscriptions, so nobody gets a second email they didn't ask for, or anyone's unsaved changes. Kentico makes it a code name of its own from its name.

Changing who can see the copy, on its **General** page, needs **Update** and **Manage access** ([Views of a dashboard](dashboard-views.md#who-can-see-this)). If saving the copy fails, no part of it is left.

## Print a dashboard

Anyone who can open a dashboard can print it or save it as a PDF.

1. Open the dashboard, and choose the view, date range and filters you want on paper.
2. Select **Print** at the right of the filter bar. A dashboard without filters has **Print** too.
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

- **Put back:** The reset restores the name, default range and tiles from the definition in code. Changes people made to them are lost, for everyone. Filters that the definition names are added again.
- **Kept:** The reset leaves the workspace, who can see the dashboard, the filters people added, **Filter by any chart item**, email subscriptions and views as they are. A tile with the same data source and title keeps its place in views. Views lose the tiles that no longer exist.

If an editor has unsaved changes and the reset changed tiles or views, **Save** asks them "Someone else saved this dashboard" ([When someone else saved first](building-a-dashboard.md#when-someone-else-saved-first)).

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Building a dashboard](building-a-dashboard.md)
- [Exporting](exporting.md)
- [Permissions](permissions.md)
