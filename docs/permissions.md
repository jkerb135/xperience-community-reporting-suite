---
title: Permissions
parent: Administrators
nav_order: 10
---

# Permissions

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Control who can read dashboards, who can build them, and who can see and export personal data, with the **Dashboards** application's permissions in **Role management**. Every permission is checked on the server each time it matters, so a user can't get around a missing permission from the browser.

## Give a role access to dashboards

1. Open **Configuration › Role management** and select the role. <!-- verify in WP-6b -->
2. Open the role's permissions, and in the application list select **Dashboards**.
3. Select the permissions the role needs, from the table below, and save.

| Permission | Lets the role |
|---|---|
| **View** | Open the Dashboards application and read the shared dashboards and those of the workspaces the role can view. Without it, the application isn't in the menu. |
| **Create** | Create dashboards (**New dashboard**). |
| **Update** | Change a dashboard's name and default range; move it to another workspace; edit its tiles: add, set properties, move, resize and remove. |
| **Delete** | Delete whole dashboards, with their tiles. |

There are no personal dashboards, and a role with **Update** can change any dashboard it can open. The permissions are for all dashboards at once; to keep a dashboard to some people, put it in a workspace ([Keep a dashboard to one workspace](#keep-a-dashboard-to-one-workspace)). **View** also lets people get those dashboards by email, where that is turned on ([Setting up email reports](email-reports-setup.md)). **View** alone gives no data: each tile also needs the permission of its data source ([Data source permissions](#data-source-permissions)).

Typical roles:

| Role | Permissions |
|---|---|
| Reads reports | View, Marketing data |
| Builds dashboards | View, Create, Update, Delete, Marketing data |
| Works with leads | The above, plus View personal data and Export personal data |

## Keep a dashboard to one workspace

A dashboard is **Shared** or belongs to a [workspace](https://docs.kentico.com/documentation/developers-and-admins/configuration/users/role-management/workspaces). The switcher above the list decides where a new dashboard goes, and **Move** changes it later ([Dashboards › Move a dashboard to another workspace](dashboards.md#move-a-dashboard-to-another-workspace)). Dashboards made under **All dashboards** are shared.

To open a dashboard of a workspace, a role needs both:

- the **View** permission of the **Dashboards** application;
- the **View** permission in that workspace for **Content hub** or for **Forms**. Either one is enough.

Dashboards has no workspace permissions of its own, and Role management doesn't mention dashboards beside the permissions of Content hub and Forms. Keep in mind that granting **View** there also opens the workspace's dashboards. Administrators can open every dashboard.

For anyone else the dashboard isn't in the list, and a link to it answers "This dashboard no longer exists", as if it had been deleted.

A workspace hides the dashboard, not its data. Someone who can't open it can still build a tile on the same data source elsewhere. To protect the data, use the [data source permissions](#data-source-permissions).

Xperience doesn't let you delete a workspace that has dashboards. Delete the dashboards first, or move them.

## Personal data

This prerelease declares these permissions but doesn't check them yet; see [Known limitations](known-limitations.md).
{: .warning }

Totals, such as submissions per week, can't identify anyone. Detail rows can: a form submission holds a name and an email address. Two permissions of the **Dashboards** application protect them: <!-- verify in WP-6b -->

| Permission | Lets the role |
|---|---|
| **View personal data** | Pick the [Rows](views.md#rows) view when a data source's rows contain personal data, and see such tiles. |
| **Export personal data** | Export those rows to CSV. Requires **View personal data** too. |

Without **View personal data**, the **Rows** view isn't offered, and a rows tile someone else built shows "You don't have permission to view personal data" without loading anything. Without **Export personal data**, the tile has no **Export CSV** button. Exports of totals need neither permission.

The data source's developer decides which columns are personal data. Every detail column counts as personal unless the developer marks it otherwise.

Developers mark columns with `ReportColumn.IsPersonalData`.
[Personal data](personal-data.md)
{: .developer }

## Data source permissions

Each data source and custom widget can require a permission of the **Dashboards** application; without it a role can't use it:

- it isn't offered in the **Add tile** dialog;
- its tiles show "You don't have permission to see this report." and load nothing, even when another user's result is cached.

| Data sources | Permission they require |
|---|---|
| Contacts (Profiles), Activities and Form submissions, which come with the library | **Marketing data** |
| Your developers' data sources and widgets | **View** unless the developer chose another; ask them |

A tile about a form can also require access to the form's workspace: the role needs **View** for the **Forms** application in that workspace. It depends on whether the developer built the data source to check it.

A permission a developer adds for their own data source appears in **Role management** under the **Dashboards** application, next to the permissions above, with the name the developer gave it. Grant it like any other. <!-- verify in WP-6b -->

## See who can't view a dashboard's tiles

When people can open a dashboard but not see all of its tiles, everyone who can edit it sees a warning with their number, such as "3 users don't have permission to see all tiles on this dashboard." Select **View users** to list each user, the tiles they can't see, and the permission they are missing. Grant it in **Role management**, or leave it if they shouldn't see that data.

- The **View users** button appears only for people who can open the **Users** application. Other editors see the number without names.
- Administrators see every tile, and people without the application's **View** permission can't open the dashboard, so neither is counted. People who can't view the dashboard's workspace aren't counted either.
- The warning is updated when a tile is added, removed or saved. After changing a role, reload the dashboard.

## Audit of exports

Every export, and every refused export, is written to the log with: <!-- verify in WP-6b -->

- the user's ID;
- the dashboard and the tile;
- the data source's identifier;
- the range;
- the number of rows.

Cell values are never written to the log, so the log holds no personal data from the export.

The log entries arrive with exporting; their category and level are described here then.

### Related pages

- [Exporting](exporting.md)
- [Personal data](personal-data.md)
- [Permissions in code](developer-permissions.md)
