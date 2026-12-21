---
title: "Walkthrough: form submissions"
parent: Marketers
nav_order: 60
---

# Walkthrough: form submissions

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Answer "how many submissions did the contact form get, week by week, and who sent them?" in three steps: a line of one form's submissions by week, then the same submissions as rows, then the rows in Excel. It uses the **Form submissions** data source that comes with the library, on the Dancing Goat example site's **Contact us** form.

## Before you start

Your role needs these permissions of the **Dashboards** application ([Permissions](permissions.md)):

| Permission | For |
|---|---|
| View, Update | Opening a dashboard and adding tiles |
| Marketing data | The Form submissions data source |
| View personal data | The submissions as rows |
| Export personal data | Exporting those rows |

## Count one form's submissions by week

1. Open a dashboard, or create one ([Dashboards › Create a dashboard](dashboards.md#create-a-dashboard)), and select **Edit dashboard**.
2. Select **Add tile**, then the **Form submissions** card. The tile is added and its properties dialog opens.
3. Fill in the dialog:

   | Field | Value |
   |---|---|
   | Title | Contact us submissions by week |
   | View | Line |
   | Measures | Submissions |
   | Split by | None |
   | Grain | Week |
   | Form (under **Form submissions settings**) | Contact us |

4. Select **Apply**. The tile shows one point per week, on each week's Monday.
5. Select **90 days** in the date range for about thirteen weeks of submissions.

The first and last weeks are usually partial: the range starts and ends in the middle of a week. They're drawn dashed, and the note under the chart says when the first week starts ([Reading a dashboard › Incomplete periods](reading-a-dashboard.md#incomplete-periods)). <!-- verify in WP-6b -->

To compare all forms instead, leave **Form** at **All forms** and set **Split by** to **Form**: each of the 5 busiest forms gets a line, the rest are added up as **Other** ([Views › Line split by a dimension](views.md#line-split-by-a-dimension)).

## See the submissions as rows

1. Select **Add tile** and the **Form submissions** card again. (To turn the line itself into rows instead, open its **Properties**.)
2. Fill in the dialog:

   | Field | Value |
   |---|---|
   | Title | Contact us submissions |
   | View | Rows |
   | Sort | Submitted, Descending |
   | Top N | 100 |
   | Form | Contact us |

3. Select **Apply**.
4. Drag the tile's bottom-right corner to make it wide enough for the form's fields ([Building a dashboard › Move and resize tiles with the mouse](building-a-dashboard.md#move-and-resize-tiles-with-the-mouse)).

The tile lists the newest 100 submissions: the date each was submitted, then the form's fields, such as name, email and message. Wider tables scroll sideways inside the tile.

**Rows** needs one form: each form has its own fields, so **All forms** isn't allowed with this view, and the dialog says "Rows needs one form." until you choose one. <!-- verify in WP-6b -->

If **Rows** isn't in the **View** list, your role doesn't have **View personal data** ([Tile messages › You don't have permission to view personal data](tile-messages.md#you-dont-have-permission-to-view-personal-data)).

## Export the submissions to Excel

1. Point at the rows tile and select **Export CSV**.
2. The **Export CSV** dialog warns that the file contains personal data and shows the number of rows and the file name, for example `marketing-overview-contact-us-submissions-2026-09-22-2026-12-20.csv`.
3. Select **Export**. The file downloads.
4. Open it in Excel. Names with accents read correctly.

The file holds every submission in the 90 days, not only the 100 the tile shows, up to the export limit of 50,000 rows ([Exporting › The row limit](exporting.md#the-row-limit)). The export is recorded in the event log ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

### Related pages

- [Views](views.md)
- [Exporting](exporting.md)
- [Permissions › Personal data](permissions.md#personal-data)
