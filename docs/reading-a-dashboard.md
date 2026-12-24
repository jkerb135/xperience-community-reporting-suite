---
title: Reading a dashboard
parent: Marketers
nav_order: 20
---

# Reading a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Choose the period a dashboard shows, compare it with the period before, narrow every tile with a filter, read the numbers behind a chart, and list the records behind a number. Everything on this page works for anyone who can open the dashboard, except single records: [showing records](#show-the-records-behind-a-number) and reading the rows of a [Rows](views.md#rows) tile need a permission; none of it changes the dashboard for other people.

## Change the date range

The bar at the top of the dashboard holds the date range. Every tile shows the same range, except one that [isn't filtered by date](#not-filtered-by) and a [text](building-a-dashboard.md#add-a-text), and changing it reloads every tile.

### Presets

Select **7 days**, **30 days** or **90 days**. Each preset ends today and counts today as one of its days: on December 20, **30 days** shows November 21 to December 20. The text next to the presets shows the exact dates. The presets follow the calendar: if you leave a dashboard open past midnight (server time), a preset that ended today moves to the new day and the tiles reload. A custom range, or a preset you stepped back with the arrows, keeps its days.

The dashboard opens with its default range, set by whoever created it ([Dashboards › Create a dashboard](dashboards.md#create-a-dashboard)).

### Custom range

1. Select **Custom**.
2. Pick the first and the last day. Both days are included. The range applies shortly after you stop changing it.

![The calendar of the custom range with a first and a last day](assets/images/reading-a-dashboard/custom-range.png)

A range that starts after it ends, goes past today or is longer than the maximum isn't applied, and a message under the field says why. A custom range has these limits:

- It can't end after today.
- It can be at most 366 days long, unless a developer set another limit.
- It can't start so early that the previous period of the same length would start before the year 1.

Days follow the clock of the server Xperience runs on, not your own time zone: a day starts at midnight there. If you work in another time zone, events near midnight can count on the day before or after.

Times in tables, [Rows](views.md#rows) tiles and the [records panel](#show-the-records-behind-a-number) are different. They show in your browser's time zone, with the offset it has on that date, as in the rest of Xperience's administration, for example "12/20/2026 5:41 PM (GMT-06:00)". The date and time are written as your administration language writes them. A column that holds only days, without times, shows the day alone, the same in every time zone. So a record near midnight can show a day before or after the day of the bar that counts it.

### Step back and forward

Select **‹** to move the whole range back by its own length, and **›** to move it forward: with 30 days selected, **‹** shows the 30 days before. **›** is unavailable while the range ends today, because a range can't go past today.

The range you choose stays while you keep working in the same browser tab, also when you open another dashboard and come back. It isn't saved on the dashboard and other people don't see it.

## Read the comparison with the previous period

Under the range the bar says which period the dashboard compares with, for example "compared with previous period (Oct 22 – Nov 20, 2026)". The **previous period** has as many days as the range and ends the day before the range starts. The bar names only the previous period; a tile compared with something else says so under its figure.

A [Number](views.md#number) tile compared with the previous period shows the change under the figure:

![A New contacts tile that shows 165, up 31% on the previous period](assets/images/views/number.png)

- "↑ 12.4% vs previous period (1,142)": the figure grew by 12.4 % from 1,142 in the previous period.
- "↓ 3.1% vs previous period (10,192)": the figure fell.

A tile can instead compare with the same dates one year earlier, or with a target:

- "↑ 12.4% vs last year (1,142)": the figure grew by 12.4 % from 1,142 in the same period last year.
- "84% of target (12,000)": the figure has reached 84 % of the target for this range. It has no arrow and no color. [Set a target](views.md#set-a-target) says how the range changes the target.

A change up is green and a change down is red. For a figure where less is better, such as a share of searches without results, it is the other way around. The comparison is always against the same filters as the figure itself.

### Incomplete periods

On a [Line](views.md#line) by week or month, the last point usually covers a week or month that isn't over yet, and the first point may start in the middle of one. The line to a last point that isn't over yet is dashed, with **Period not complete** in the legend: read it as "so far", not as a drop. A first point that starts late isn't dashed; a note under the chart says so, for example "Grain: week (Monday start). First week partial: starts Nov 21."

![New contacts by week, with a dashed line to the last week and the note under the chart](assets/images/views/line.png)

A [Bar or Column by date](views.md#bars-and-columns-by-date) doesn't dash anything. Its note says when the first week or month is partial and when the last period isn't complete.

## Filter the whole dashboard

The round purple button with a funnel at the bottom left of the dashboard, called **Filter**, opens the filters. It is there on every dashboard and stays in view while you scroll. **Country**, **State**, **Channel** and **Form** come with the library ([Filter by country, state, channel or form](built-in-data-sources.md#filter-by-country-state-channel-or-form)); developers can add others. An editor [chooses the filters](dashboards.md#choose-the-filters) of each dashboard, and can let it [open with values already chosen](dashboards.md#values-the-dashboard-opens-with). A [view](dashboard-views.md#filters-in-a-view) can do that too, or lock a filter to them. When no filter fits the tiles you see, the panel says "There are no filters for the tiles you see here.", but [selecting a chart item](#filter-by-selecting-a-chart-item) can still filter the dashboard.

1. Select **Filter**, the round button. The **Filters** side panel opens with a field for each filter.
2. Choose one or more values in a field ([Choose several values from a list](#choose-several-values-from-a-list)). **All** shows while nothing is chosen. To remove a filter, take out its values; **Clear all** sets every filter to **All**. A filter your view locks shows its values as text with "Set by this view." and can't be changed.
3. Select **Apply**. **Cancel** closes the panel without changing anything.

![The Filters side panel with Bank transfer chosen under Payment method and the list open](assets/images/reading-a-dashboard/filter-bar.png)

A tile shows data that matches **any** chosen value of a filter. Different filters apply together (AND): two countries and one channel show what is from either country and also on that channel.

The number on the button counts the filters in use, not the chosen values. A screen reader reads it as, for example, "Filter (1)".

In edit mode, the same button manages the filters instead: which ones the [dashboard has](dashboards.md#choose-the-filters), or what the [chosen view](dashboard-views.md#filters-in-a-view) does with them. The values you chose before you started to edit stay in use, and you can clear them under **Applied filters**.

Only the tiles that follow the filter reload; the others keep their data.

### Applied filters

While any filter is in use, an **Applied filters:** bar shows under the date range, also for values that the dashboard or a view opens with, or that a view locks. It has one tag for each filter, such as "Country: Albania (+1)": the first value, and how many more there are. Point at a tag to see all of them.

![The Applied filters bar with Clear all, Save as view and a tag each for Country and Channel](assets/images/reading-a-dashboard/applied-filters.png)

- Select the **x** on a tag to take that filter out. It goes to **All** at once.
- Select **Clear all** to take out every filter at once.
- A filter your view locks has no **x**, and **Clear all** leaves it. Its tooltip ends with "Set by this view." **Clear all** isn't shown when every filter in use is locked.
- With **Update**, **Save as view** starts a new view with these filters ([Views of a dashboard](dashboard-views.md#save-the-filters-youre-using-as-a-view)).

### Choose several values from a list

The **Filters** panel, the [view panels](dashboard-views.md#make-a-view) and the [subscription panel](email-reports.md#get-a-dashboard-by-email) use the same field to choose several things.

- Select the field to open the list. Select an option to choose it, and select it again to take it out. The list stays open.
- Type to filter the list.
- Each chosen option shows as a tag with an **X** button that takes it out. The circled **X** at the right clears the field.
- A saved value that the list no longer offers shows as the value and "(no longer available)", so you can take it out.

With a keyboard, the arrow keys open the list and move in it, **Enter** chooses an option or takes it out, **Backspace** takes out the last chosen option, **Escape** closes only the list, and **Tab** leaves the field without choosing.

### Filter by selecting a chart item

Some charts are linked to a filter: select a bar, a column, a slice, a line, a country on a map or a funnel step, and the dashboard filters to that item alone. It's the same as choosing only that value in the **Filters** panel and selecting **Apply**, so it replaces any other values chosen in that filter. Every tile that follows the filter reloads, the chart you selected included unless the tile [ignores the filter or has fixed values for it](#not-filtered-by), and your other filters keep their values. The filter shows under [Applied filters](#applied-filters).

![The New contacts by country bar chart with the pointer on a bar and a tooltip that ends with Select to filter by Country or show records](assets/images/reading-a-dashboard/chart-link.png)

A dashboard can let you filter by a chart item even when its **Filters** panel doesn't have that filter. You clear such a filter under **Applied filters**, or by selecting the item again.

When an item can also [show its records](#show-the-records-behind-a-number), selecting it opens a menu first: choose **Filter by** and the filter's name.

In a [split Bar or Column](views.md#split-bars-and-columns):

- Selecting a part filters by the bar's group, shows the records behind just that part, or asks which of the two, depending on what is offered.
- Selecting a legend entry filters by that part's value, when the split field stands for a filter.
- The **Other** part and the **Other** bar have no records.

To undo it, select the same item again while it's the only chosen value, which sets that filter back to **All**; from the menu, that is **Stop filtering by**. You can also open the **Filters** panel, take out the value or select **Clear all**, and select **Apply**.

| Chart | With a mouse | With a keyboard |
|---|---|---|
| [Bar](views.md#bar) or [Column](views.md#column) | Select a bar or column. | Move to a bar or column with Tab, then press Enter or Space. |
| [Donut](views.md#donut) | Select a slice or its legend entry. | Move to the legend entry with Tab, then press Enter or Space. |
| [Split Bar or Column](views.md#split-bars-and-columns) | Select a part or a legend entry. | The parts in the chart can't be reached. Move to a legend entry with Tab, or select **Show as table** and move to a value, then press Enter or Space. |
| [Line split by a dimension](views.md#line-split-by-a-dimension) | Select a line or its legend entry. | Move to the legend entry with Tab, then press Enter or Space. |
| [Map](views.md#map) | Select a shaded country. | Move to a country with Tab, then press Enter or Space. |
| [Funnel](custom-widgets.md#map-and-funnel) | Select a step or its list entry. | Move to the list entry with Tab, then press Enter or Space. |

The tooltip of a linked bar, column, slice, line, country or step ends with "Select to filter by" and the filter's name, followed by "or show records" when it has both, as does the accessible name of a bar, a column or a country. While only one value of the filter is chosen, its legend entry is shown as pressed, in bold.

A chart is linked when what it's grouped or split by stands for a filter, for example a country, a channel or a form ([Data sources that come with the library](built-in-data-sources.md#select-a-chart-item-to-filter)). In the following cases nothing is linked to a filter, though some of these items [show records](#show-the-records-behind-a-number):

- No chart is linked while you're in edit mode, on a printed dashboard or its PDF, or in a dashboard email.
- The items of a chart over time that isn't split, including a Bar or Column by date, aren't linked, and neither are tables and Number tiles. In **Show as table**, only names and values that stand for something a filter offers are linked.
- The **Other** and **(none)** items aren't linked. A part of a split bar still filters by its bar's group, also when the part is **Other** or **(none)**.
- An item the filter doesn't offer you isn't linked, such as a country a developer's limit keeps from you. It still counts in the chart.
- A chart isn't linked when its filter can't be set: the dashboard doesn't have the filter and an editor turned off [Filter by any chart item](dashboards.md#filter-by-any-chart-item), the view locks it or [leaves it out](dashboard-views.md#filters-in-a-view), or the tile doesn't read it. For example, an Activities tile that doesn't count only form submissions has no links to the **Form** filter. A chart on a tile that ignores the filter, or has fixed values for it, keeps its links while the filter reaches another tile: selecting an item filters the other tiles.

### Not filtered by

A tile whose data source doesn't read a filter ignores it. While that filter is in use, the top right corner of such a tile, or the line under its title when it is narrow, says **1 filter not applied**, or how many, so a number that doesn't change when you filter isn't mistaken for a filtered one. Point at it, tap it or move to it with Tab to see which, for example **Not filtered by Country**. **Escape** closes the list. On paper and in a PDF, the lines are written out under the title. A [text tile](building-a-dashboard.md#add-a-text), and any tile a developer marked as the same whatever you choose, never says this.

![The Carts and orders tile saying 1 filter not applied, with its list open: Not filtered by Payment method](assets/images/reading-a-dashboard/not-filtered-by.png)

An editor can also set a tile to [ignore a filter or always use some of its values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values). A tile that ignores a filter lists it in the same way, unless your view locks that filter. A tile with fixed values always has the icon, and its list says for example **Always filtered by Country: Germany**. When you choose something else in that filter, it counts as not applied.

An icon without a label means that every filter in use is applied, but there is something to know about the tile. **Not filtered by date range** in its list means the tile shows the same data whatever range you choose. Either its data source has no date to filter on, or its [**Date**](views.md#pick-the-date) is **None (all dates)**, which is the default for [Content items](built-in-data-sources.md#content-items). **Shows only the rows your permissions let you see** in the list of a Rows tile means that rows of workspaces or channels you can't view are left out.

## Show the records behind a number

Open a side panel that lists the records a figure counts, such as the orders of one status. This is offered only for some data sources, and only to people with the right permission ([Permissions › Who can show records](permissions.md#who-can-show-records)). If you're offered nothing, you don't have it, or the data source has no records to list.

Some data sources list only the records of the workspaces or channels you can view. When that leaves records out, the panel says how many:

| The list | What the panel says |
|---|---|
| The list holds all the records you can view. | **Showing 2 of 100 records**: "You don't have permission to view the other 98. The total on the dashboard counts all of them." |
| The list is cut off at 500. | **Showing the first 500 of the 800 records you can view**: "You don't have permission to view another 200. The total on the dashboard counts all of them." Below it: "Choose a shorter range or filter the dashboard to see the others you can view." |
| The list is empty, because you can view none of the selected records. | **You can't view these records**: "You don't have permission to view any of the 33 records. The total on the dashboard counts all of them." |

The records are counted when the panel opens. So the numbers can differ from the tile's figure, which may be cached, or count something other than records, such as unique people. If counting fails or takes too long, the panel shows the list under the heading **Filtered by your permissions**: "This list shows only the records your permissions let you see. It may not match the total, which counts every record."

When you may view all the records, there is no note. When you can view none of the data, **Show records** isn't offered.

Select a number, a bar, a column, a part of a split bar, a slice, a country, a funnel step, a line, one point of a line, or a legend entry. When the item also [filters the dashboard](#filter-by-selecting-a-chart-item), a menu asks which you want: **Filter by** (or **Stop filtering by**) and the filter's name, or **Show records**. Otherwise the records open at once.

The panel is titled with the tile, the item and the range, such as "New contacts by country: Germany, Sep 24 – Dec 22, 2026". A tile that isn't filtered by date has no range in the title. For a bar, column or part by date, the title names that period, such as "Nov 1 – 30, 2026", not the whole range.

- It lists up to 500 records, the newest first. With more, and none left out for your permissions, it says "Showing the first 500 records in this selection. Choose a shorter range or filter the dashboard to see the others."
- The panel shows 25 records a page. With more, page buttons under the table and a text such as "26–50 of 80" move you through them.
- Select a column's header to sort by it, and again to reverse the order; with a keyboard, move to it with **Tab** and press **Enter**. Records without a value come last either way. Pages and sorting cover only the records listed, so with more than 500, sorting orders only the newest 500.
- Point at a cut-off long text to see it whole. A wide table scrolls sideways.
- Times show in your time zone, while the range and the bars follow the server's days ([Change the date range](#change-the-date-range)).
- The records follow the tile's settings and date, your filters and any limit on what you may see. They're read each time the panel opens, so they can be newer than a cached figure.
- A point of a line lists its day, week or month, as far as that lies in the dashboard's range. So does a bar, column or part by date. The line itself, or its legend entry, lists the whole range.

With a keyboard, move with Tab to a number, bar, column, country or legend entry and press **Enter**. For one point of a line or one part of a split bar, select [**Show as table**](#see-a-charts-numbers-as-a-table), where each value that has records is a button. In the menu, the arrow keys move between the choices. **Escape** closes the menu or the panel, and the focus goes back.

Records aren't offered in edit mode, on paper or in a PDF, in dashboard emails, in exports, to AIRA or to the MCP server. [Table](views.md#table) and [Rows](views.md#rows) tiles don't offer them either, and neither does an **Other** item. The legend of a split Bar or Column only filters.

## Read a map and a funnel

On a [Map](views.md#map), darker countries have higher values; the scale under the map says which. Read the **Not on the map:** line under it too: those values are part of the figures but have no country to shade.

A funnel lists its steps next to the chart, each with its value. From the second step on it also says, for example, "23.6% of the first · 23.6% from the previous".

## See a chart's numbers as a table

Every chart (Line, Bar, Column, Donut, Map and funnel) can show its data as a table instead.

1. Point at the tile, or move the keyboard focus into it. Its buttons appear in its top corner.
2. Select **Show as table**. The chart is replaced by a table of the same numbers.
3. Select **Show as table** again to go back to the chart.

![The weekly figures of a chart shown as a table](assets/images/reading-a-dashboard/show-as-table.png)

A map's table lists the countries by value, with the groups without a country last. A funnel's table has the columns **Step**, **Value**, **Of the first step** and **From the step before**, with "–" where the step compared with is 0.

Where an item of the chart can be selected, its name in the table is a button too; in a Line chart over time and a split Bar or Column, each value that can be selected is one. The table of a split chart has one column per part. For a chart [stacked to 100%](views.md#split-bars-and-columns), each value comes with its share, such as "11 (73.3%)".

The table is also what [Export CSV](exporting.md) writes for a chart, without those shares.

Wide tables scroll sideways inside their tile, and every table scrolls down; cells are never cut off. A Rows tile says under the table how many rows it shows; [Export CSV](exporting.md) gives you all the rows you may see.

## Views of a dashboard

An editor can give roles or people their own selection of a dashboard's tiles, called a view ([Views of a dashboard](dashboard-views.md)). You can switch between everything you may see: the whole dashboard and the views open to you. A **View** drop-down above the date range appears when there is more than one. You start on the first view that lists you, otherwise on the whole dashboard, otherwise on the first view you can see. Date range and exports work the same in every view, and a tile that needs a permission you lack is still hidden from you. A view can [set filters](dashboard-views.md#filters-in-a-view): when you open one, the filters it opens with values start at those, and your other choices stay.

People who can edit the dashboard start on the whole dashboard, and the drop-down lists **Whole dashboard** and every view. If you can see nothing of a dashboard, it isn't in your list and its link says "This dashboard no longer exists."

## Hidden tiles

A tile shows only to people who have the permission its data source or widget names. For everyone else it isn't on the page at all: not its data, not its title, not a message. You can't tell that a tile is missing. A Rows tile is different when only its records are kept from you: it shows, with "You don't have permission to see these records."

- Rows left empty close up, so the tiles below move up. An empty space beside a tile you can see stays as it is.
- A filter that no tile you can see follows isn't offered in the **Filters** panel.
- When no tile is left, the dashboard says "There are no tiles for you on this dashboard".

If a dashboard seems to lack a tile a colleague has, ask an administrator whether your role has the permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)). Editors see such tiles in edit mode as [Hidden from you](tile-messages.md#hidden-from-you).

## On a small screen

When the dashboard is narrower than 900 pixels, the menus beside it not counted, for example on a tablet or in a narrow window, it changes as follows:

- Tiles are shown in one column, in reading order: left to right, then top to bottom.
- A note says "Tiles are shown in one column. To move or resize tiles, use a wider window."
- Tiles can't be moved or resized, but adding, properties, export and remove still work.

![The dashboard on a phone-sized screen with its tiles in one column](assets/images/reading-a-dashboard/small-screen.png)

Widen the window to get the grid back. Nothing about the layout changes for anyone else.

### Related pages

- [Views](views.md)
- [Exporting](exporting.md)
- [Tile messages](tile-messages.md)
