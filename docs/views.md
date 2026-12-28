---
title: Views
parent: Marketers
nav_order: 40
---

# Views

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

A view is how a data source tile shows its data: one number, a line over time, bars, columns, a donut, a world map, a table of totals, or the detail rows. Pick it in the tile's properties; each view then asks only for the fields it needs.

## Choose a view

1. Open the tile's properties ([Building a dashboard › Set a tile's properties](building-a-dashboard.md#set-a-tiles-properties)).
2. Choose the **View**. The list holds only the views this data source supports; the text under it says which, for example "This data source offers: Number, Line, Bar, Column, Donut, Map, Table."
3. If the panel has a **Date** field, choose the [date the range filters on](#pick-the-date).
4. Fill in the fields that appear for the view, described below.
5. Select **Apply**.

A data source offers its fields in three kinds, and the fields of each view only list fields of the kind they need:

| Kind | What it is | Examples |
|---|---|---|
| Measure | A measure is a number that can be added up or counted. | New contacts, Submissions, Revenue |
| Dimension | A dimension is something to group by. | Country, Activity type, Form |
| Date | This is the date the range filters on. A tile follows one date, or none. | Created, Submitted, Logged |

### Which views a data source offers

| View | Needs |
|---|---|
| Number, Table | These views need a measure. Every data source has at least one. |
| Line | This view needs a date. |
| Bar, Column, Donut | These views need a dimension or a date. |
| Map | This view needs a dimension that holds countries. |
| Rows | This view needs detail rows, which only some data sources offer. |

## Pick the date

A data source can offer more than one date, such as the day a contact was created and the day it was last changed. The **Date** field then appears in the tile's properties, above the view's own fields. It offers these choices:

- The data source's usual date is the one a tile follows unless you choose otherwise.
- Each other date the data source offers is listed too.
- **None (all dates)** is offered where the data source can ignore the range: an SQL data source, or a source that has no usual date.

The field shows only when there is something to choose. The date you pick is the tile's only date: the dashboard's range filters on it, and **Line** and grouping by date use it. When a data source has several dates, **Group by** and **Sort** list them as one field named **Date**, which stands for the date you picked.

With **None (all dates)** the tile ignores the range. It can't use the **Line** view, group by date or compare its number: **Compare with** and its target are hidden, and **Apply** refuses a **Line** view or a grouping by date. On the dashboard it says [Not filtered by date range](reading-a-dashboard.md#not-filtered-by).

If a developer removes the date a tile follows, the tile asks to be [configured](tile-messages.md#configure-this-tile). It doesn't switch to another date.

## Number

The Number view shows one measure as a big figure for the whole range.

| Field | Meaning |
|---|---|
| **Measure** | Choose the measure to show. This field is required. |
| **Compare with** | This field sets what the tile shows under the figure: **None** (the default), **Previous period**, **Same period last year** or **Target** ([Reading a dashboard › Read the comparison with the previous period](reading-a-dashboard.md#read-the-comparison-with-the-previous-period)). |
| **Target per month** or **Target** | Type the number to reach, which must be greater than 0. The field shows when **Compare with** is **Target** and a measure is chosen. |

A range with no data shows 0. An average of nothing, such as the average order value of a range without orders, shows "No data for this range" instead. A tile has no comparison when the other period has nothing to average.

**Same period last year** is the same dates one year earlier, with February 28 for February 29. Where your data doesn't go back a year, a count or a sum compares with 0, and an average has no comparison.

![A Number tile with the change on the previous period](assets/images/views/number.png)

### Set a target

The measure decides which field you get:

| Measure | Field | What the figure is measured against |
|---|---|---|
| Values that add up over time, such as counts and sums | **Target per month** | The figure is measured against the range's share of the target, counted by days, month by month. |
| Averages, rates and unique counts | **Target** | The figure is measured against the number you type, whatever the range. |

With 3,000 per month, 7 days of a month with 30 days are measured against 700, and April 16 to May 31 against 4,500 (1,500 for April and 3,000 for May). A range that includes today counts today and is measured against its whole share.

Type 25 for 25%, and seconds for a duration.

## Line

The Line view shows measures over time, with one line per measure.

| Field | Meaning |
|---|---|
| **Measures** | Choose 1 to 6 measures of the same format, and each gets a line. This field is required. |
| **Split by** | Leave this field at **None** for one line per measure. To split one measure into groups, see [Line split by a dimension](#line-split-by-a-dimension). |
| **Grain** | Choose **Day**, **Week** or **Month** to get one point per day, per week or per month. |

- Weeks start on Monday, and each point sits on its week's Monday. Months start on the first day of the month.
- A week or month that the range only partly covers is a partial point; the line to the last one is dashed ([Reading a dashboard › Incomplete periods](reading-a-dashboard.md#incomplete-periods)).
- A day, week or month without data shows as 0 for counts and sums, such as orders, revenue or new contacts. For averages and rates the line breaks instead, because an average of nothing isn't 0; **Show as table** shows "–" there.
- The lines share one axis, so all measures of a Line must have the same format. A count and a percentage, or a count and an amount of money, are refused when you select **Apply**, with "The measures of a Line view must have the same format. Put a count and a percentage, for example, on separate tiles." The same view is refused in code (`DashboardProvisioner`) and by the [MCP server](mcp-server.md), and a stored tile like that [asks to be configured](tile-messages.md#configure-this-tile).

![A Line tile by week](assets/images/views/line.png)

## Line split by a dimension

A split Line shows one measure over time, as one line per group of a dimension, such as activities by type or submissions by form.

| Field | Meaning |
|---|---|
| **Measures** | Choose exactly one measure. |
| **Split by** | Choose the dimension to split by. |
| **Grain** | Choose **Day**, **Week** or **Month**, as in [Line](#line). |

- The 5 groups with the largest value over the whole range get a line each: the total for measures that add up, such as a count of orders, and the range's own value for averages, rates and unique counts. A group whose total is small doesn't get a line for peaking on one day.
- Every other group is added up into one line called **Other**.
- There's no **Other** line for measures that can't be added up across groups, such as counts of unique contacts: adding them would count the same person more than once. Those tiles show the top 5 only.
- A group without a value, such as contacts with no country, is called **(none)**.

![Activities by type, one line per activity type](assets/images/views/line-split.png)

## Bar

The Bar view shows one measure by one field, as horizontal bars from largest to smallest. Grouped by the date, the bars are [in date order](#bars-and-columns-by-date).

| Field | Meaning |
|---|---|
| **Group by** | Choose the dimension or the date to make bars of. This field is required. |
| **Grain** | This field appears when you group by the date, and gives a bar per day, week or month. |
| **Measure** | Choose the measure the bars show. This field is required. |
| **Top N** | This field sets how many of the largest groups get a bar, from 5 to 50. |
| **Group the rest as "Other"** | This option adds one more bar, **Other**, with the total of every group past the top N. |
| **Split by** | Leave this field at **None** for one value per bar. To cut every bar into parts, see [Split bars and columns](#split-bars-and-columns). |
| **Arrange as** | Choose **Side by side** (the default), **Stacked** or **Stacked to 100%**. The field shows only when **Split by** is set and the measure adds up. |

- **Other** counts toward the limit of 50 bars, so with **Other** on, **Top N** can be at most 49.
- **Other** appears only when there are more groups than **Top N**, and never for measures that can't be added up across groups.

![Submissions by form as bars](assets/images/views/bar.png)

### Bars and columns by date

Group a Bar or [Column](#column) by the date the tile follows to compare days, weeks or months. It shows every period of the range in date order, so **Top N** and **Group the rest as "Other"** don't apply and the panel hides them.

- A period without data shows 0 for counts and sums. For averages and rates its place stays empty. Empty periods before the first or after the last period with data aren't drawn.
- A chart holds at most 50 periods, counting partly covered ones. With more, the tile shows [a message](tile-messages.md#too-many-periods-for-a-chart) instead. 90 days by **Day** is too many, and so is a year by **Week**. Group by **Week** or **Month**, pick a shorter range, or use a [Line](#line).
- All bars or columns have the same color, unless you [split them](#split-bars-and-columns).
- A period is named in your language, such as "Nov 2026" for a month. A day, or a week's Monday, reads like "Nov 21, 2026".
- A note under the chart names the grain for **Week** and **Month** and says when the first week or month is partial. For every grain it says "The last period isn't complete." when that period isn't over or the range ends within it.

## Column

The Column view has the same fields and rules as [Bar](#bar), and draws vertical columns. Grouped by the date, it follows [the date rules](#bars-and-columns-by-date).

When the columns are narrow, names are slanted and long ones are cut off; dates skip some labels instead. Values that don't fit are left out. The tooltip and [**Show as table**](reading-a-dashboard.md#see-a-charts-numbers-as-a-table) have them.

![New contacts by week as columns with their values](assets/images/views/column.png)

## Split bars and columns

Set **Split by** on a Bar or Column view to cut each group into parts, for example orders by country, split by status. Pick a dimension other than the one in **Group by**. It can't be a date.

| **Arrange as** | What you see | Use it to |
|---|---|---|
| **Side by side** (the default) | You see one bar per part, next to each other. A part without a value there takes no room. | Use it to compare the parts. |
| **Stacked** | You see the parts on top of each other in one bar. | Use it to compare the totals. |
| **Stacked to 100%** | You see each part as its share of its bar's total, on an axis from 0 to 100%. | Use it to compare what the bars are made of. |

![Orders by month and status as stacked columns with a total on each and a legend](assets/images/views/column-split.png)

**Which parts you get**

- The 5 largest values of the split field over the whole range get a part each. Every bar uses the same 5, with a legend under the chart.
- For a measure that adds up, such as a count of orders, everything else is a grey part called **Other**.
- For averages, rates and unique counts there is no **Other** part: the rest is left out, and a bar with nothing in the top 5 isn't drawn. The largest values are those with the largest figure for the range as a whole.
- These measures can't be stacked, so the panel hides **Arrange as**.

**Which bars you get**

- Grouped by a date, you get [every period in date order, at most 50](#bars-and-columns-by-date), as without a split.
- Otherwise you get the **Top N** groups with the largest totals, and, for a measure that adds up, the **Other** bar if you checked it. For averages, rates and unique counts, each group is ranked by its own figure for the range.

**Values on the chart**

- A stacked bar shows its total at its end, when there is room. No totals show when any value in the chart is below 0.
- A bar stacked to 100% shows no total. A bar whose total is 0 stays empty.
- Side-by-side bars show their values only when there is room.
- A part too small to see is drawn about 3 pixels long. In a stack, its largest part gives up that length, so the bar still ends at its total. In a stack too short for that, small parts can stay hard to see. The tooltip and [**Show as table**](reading-a-dashboard.md#see-a-charts-numbers-as-a-table) always have the exact values.
- The tooltip always has the value. Stacked to 100%, it adds the share, such as "11 (73.3%)".

![Share of each status by month as columns stacked to 100%, with a tooltip giving the value and share of one part](assets/images/views/column-stacked-100.png)

A share needs values of 0 or more. If any value of a chart stacked to 100% is below 0, such as a refund, the tile shows [a message](tile-messages.md#values-below-0-have-no-share-of-a-total) instead of the chart.

[**Show as table**](reading-a-dashboard.md#see-a-charts-numbers-as-a-table), CSV files and emails have one row per bar and one column per part. Stacked to 100%, **Show as table** gives each value with its share, while CSV files and emails keep the plain values. A cell is empty where a part has no value. Grouped by date, a count or a sum shows 0 there instead.

To filter the dashboard or list records from a part, see [Reading a dashboard](reading-a-dashboard.md#filter-by-selecting-a-chart-item).

## Donut

The Donut view has the same **Group by**, **Grain**, **Measure**, **Top N** and **Other** fields as [Bar](#bar), and draws a donut. Each group is a slice, labeled with its value and its share of the total. On a narrow tile the legend moves below the donut. Grouped by the date, a Donut still shows the largest periods first, with **Top N** and **Other**.

- The total in the center and the shares count every group, also those past **Top N**. When **Other** is off and groups were left out, a line under the donut says so; the ring itself shows only the groups in the legend.
- Averages, rates and unique counts show no total and no shares, because the values of separate groups don't add up to a whole. A [Bar](#bar) usually suits them better.

![Submissions by form as a donut with values and shares](assets/images/views/donut.png)

## Map

The Map view shows one measure by a dimension that holds countries, drawn as a world map. Each country is shaded from light to dark purple by its value, with a scale under the map; countries without a value are light gray. Point at a country to see its name, and its value if it has one. The map doesn't pan or zoom.

| Field | Meaning |
|---|---|
| **Countries** | Choose the dimension that holds countries. This field is required, and it lists only such dimensions. |
| **Measure** | Choose the measure that shades the countries. This field is required. |

- Every country is shown: there is no **Top N** and no **Other**. A map holds at most 300 rows; with more groups, the tile shows an error.
- What can't be shaded is listed under the map after **Not on the map:**. That is groups without a two-letter country code, and codes the world map doesn't have.
- For a measure that adds up, such as a count of orders or their revenue, the groups without a country code are added into one, **No country**. For other measures, such as unique counts and averages, they stay separate, for example **(none)**, so that nobody is counted twice. **New contacts** is a unique count, so it shows **(none)**.
- A stored Map view whose dimension no longer holds countries shows [Configure this tile](tile-messages.md#configure-this-tile).

![New contacts by country as a world map shaded by value, with a scale and a Not on the map line under it](assets/images/views/map.png)

## Table

The Table view shows measures grouped by up to two fields, as a table you can read and sort.

| Field | Meaning |
|---|---|
| **Group by** | Choose 0, 1 or 2 fields. With none, the table has one row of totals. Grouping by the date shows **Grain**. |
| **Measures** | Choose 1 to 6 measures, and each is a column. This field is required. |
| **Sort** | Choose the column to sort by, and **Ascending** or **Descending**. Without a choice, the table sorts by the first measure, largest first. |
| **Top N** | This field sets how many rows to show, from 1 to 500. |

Grouping columns come first, then the measures in the order you picked them. A date column shows the first day of each day, week or month.

![Pages with their activities and unique contacts as a table](assets/images/views/table.png)

## Rows

The Rows view shows the data source's detail rows, one row per record. For **Form submissions**, that is one row per submission, with the form's fields.

| Field | Meaning |
|---|---|
| **Sort** | Choose the column to sort by, and the direction. |
| **Top N** | This field sets how many rows to show on screen, from 1 to 500. [Export CSV](exporting.md) includes every row, up to the export limit. |

- The columns are set by the data source, sometimes by its settings: the chosen form's fields, for example. You don't pick them.
- A tile shows at most 10 columns of the data source, and 5 that a developer added to it.
- Detail rows can hold personal data, such as names and email addresses. Only people with the permission for single records see them; others see "You don't have permission to see these records." ([Permissions › Detail rows and personal data](permissions.md#detail-rows-and-personal-data)).
- Some data sources show each person only the rows of the workspaces or channels they can view. The tile's info icon then says **Shows only the rows your permissions let you see**.

### Related pages

- [Building a dashboard](building-a-dashboard.md)
- [Reading a dashboard](reading-a-dashboard.md)
- [Exporting](exporting.md)
