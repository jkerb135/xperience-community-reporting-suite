---
title: "Walkthrough: form submissions"
parent: Marketers
nav_order: 60
---

# Walkthrough: form submissions

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Answer "how many submissions did the contact form get, week by week, and who sent them?" in three steps: a line of one form's submissions by week, then the same submissions as rows, then the rows in Excel. It uses the **Form submissions** data source that comes with the library, on the Dancing Goat example site's **Contact Us** form.

## Before you start

Your role needs these permissions of the **Dashboards** application ([Permissions](permissions.md)):

| Permission | For |
|---|---|
| View, Update | They let you open a dashboard and add tiles. |
| Marketing data | It lets you use the Form submissions data source. |
| Export | It lets you download the rows. |

To add the tile it also needs **View** for the **Forms** application in the form's workspace. People who only read the dashboard need neither **Marketing data** nor that access to see the line. To see the submissions in the rows tile, they need **View** for **Forms** in the form's workspace.

## Count one form's submissions by week

1. Open a dashboard, or create one ([Dashboards › Create a dashboard](dashboards.md#create-a-dashboard)), and select **Edit dashboard**.
2. Select **Add tile**, the dashed strip below the last tile, then the **Form submissions** card under **Build your own**, then **Add tile** in the dialog.
3. Point at the new tile, select **Properties** on its bar, and fill in the panel:

   | Field | Value |
   |---|---|
   | Title | Contact us submissions by week |
   | View | Line |
   | Measures | Submissions |
   | Split by | None |
   | Grain | Week |
   | Forms (under **Form submissions settings**) | Contact Us |

4. Select **Apply**. The tile shows one point per week, on each week's Monday.
5. Select **90 days** in the date range for about thirteen weeks of submissions.
6. Select **Save** in the top right when you're happy with the dashboard. Until then only you see the new tile ([Building a dashboard › Save or cancel your changes](building-a-dashboard.md#save-or-cancel-your-changes)).

![Contact Us submissions by week over 90 days](assets/images/walkthrough-form-submissions/by-week.png)

The first and last weeks are usually partial: the range starts and ends in the middle of a week. The line to the last week is dashed, and the note under the chart says when the first week starts ([Reading a dashboard › Incomplete periods](reading-a-dashboard.md#incomplete-periods)).

To compare all forms instead, leave **Forms** empty and set **Split by** to **Form**: each of the 5 busiest forms gets a line, the rest are added up as **Other** ([Views › Line split by a dimension](views.md#line-split-by-a-dimension)).

## See the submissions as rows

1. Add a **Form submissions** tile again and open its **Properties**. (To turn the line itself into rows instead, open its **Properties**.)
2. Fill in the panel:

   | Field | Value |
   |---|---|
   | Title | Contact us submissions |
   | View | Rows |
   | Sort | Submitted, Descending |
   | Top N | 100 |
   | Forms | Contact Us |

3. Select **Apply**.
4. Drag the tile's bottom-right corner to make it wide enough for the form's fields ([Building a dashboard › Move and resize tiles with the mouse](building-a-dashboard.md#move-and-resize-tiles-with-the-mouse)).

Select **Save** to publish it. The tile lists the newest 100 submissions: the date each was submitted, then the form's fields, such as name, email and message. Wider tables scroll sideways inside the tile.

![Contact Us submissions as rows with name, email and message](assets/images/views/rows.png)

With several forms, or all of them, the rows show only the date and the form's name, because each form has its own fields.

## Export the submissions to Excel

1. Point at the rows tile and select **Export CSV**. A file such as `marketing-overview-contact-us-submissions-2026-09-22-2026-12-20.csv` downloads.
2. Open it in Excel. The file says it is UTF-8, so names with accents read correctly.

![The message Exported 63 rows after the download](assets/images/walkthrough-form-submissions/export.png)

The file holds every submission in the 90 days, not only the 100 the tile shows, up to the export limit of 50,000 rows ([Exporting › The row limit](exporting.md#the-row-limit)). The export is logged ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

### Related pages

- [Data sources that come with the library](built-in-data-sources.md)
- [Views](views.md)
- [Exporting](exporting.md)
- [Permissions](permissions.md)
