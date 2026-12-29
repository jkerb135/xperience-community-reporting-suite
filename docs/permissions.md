---
title: Permissions
parent: Administrators
nav_order: 10
---

# Permissions

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Control who can read dashboards, who can build them, and who can export their data, with the **Dashboards** application's permissions in **Role management**. Every permission is checked on the server each time it matters, so a user can't get around a missing permission from the browser.

## Give a role access to dashboards

1. Open **Configuration › Role management**, select the role, and open **Permissions**.
2. Select **Add permission set**, and under **For** choose **Dashboards**.
3. Under **allow users to**, choose the permissions the role needs, from the table below, and save.

![A role's permission set for the Dashboards application, with View, Export and Marketing data chosen](assets/images/permissions/role-permissions.png)

| Permission | Lets the role |
|---|---|
| **View** | The role can open the Dashboards application and read the shared dashboards and those of the workspaces the role can view, and [print](dashboards.md#print-a-dashboard) them; printing doesn't need **Export**. Without it, the application isn't in the menu. |
| **Create** | The role can create dashboards (**New dashboard**) and copy the ones it sees the whole of ([Clone](dashboards.md#clone-a-dashboard)). |
| **Update** | The role can change a dashboard's name, default range and [filters](dashboards.md#choose-the-filters); move it to another workspace; edit its tiles: add, set properties, move, resize and remove, and save or revert those changes; [reset a system dashboard to the original](dashboards.md#reset-a-dashboard-to-the-original). |
| **Delete** | The role can delete whole dashboards, with their tiles, except [system dashboards](dashboards.md#delete-a-dashboard). |
| **Export** | The role can download the tiles it can see as CSV files ([Exporting](exporting.md)). Without it, tiles have no **Export CSV** button. |
| **Manage access** | With **Update**, the role can choose who can see a dashboard and each of its views (**Everyone with View**, or **Only these roles and users**) on its **General** page, or in the **New view** panel for a view not saved yet. It can also delete a view that anyone but administrators can see ([Views of a dashboard](dashboard-views.md#who-can-see-this)). With **Create**, it can choose who can see the whole dashboard on the **New dashboard** form. Without it, a dashboard you create is for you and administrators only. An editor without it can still make views, rename them, choose their tiles and arrange them. |
| **Manage subscriptions** | The role can see who gets a dashboard by email, and add, change and end the subscriptions of other people ([Dashboards by email](email-reports.md#subscribe-your-colleagues)). Everyone with **View** manages their own. |
| **Manage test traffic** | The role can open and change the site's one [test traffic rule](test-traffic.md) with the **Test traffic** button on the list of dashboards. It needs **View** as well. The rule changes the numbers of everyone's dashboards, in every workspace. The page shows counts of all activities and lists their values, such as page names and referring sites, without **Marketing data**. |

There are no personal dashboards, and a role with **Update** can change any dashboard it can open. The permissions are for all dashboards at once; to keep a dashboard to some people, put it in a workspace ([Keep a dashboard to one workspace](#keep-a-dashboard-to-one-workspace)) or restrict it to [only these roles and users](dashboard-views.md#who-can-see-this). A dashboard made in the admin starts as [only these roles and users](dashboard-views.md#who-can-see-this), with its creator chosen. Whoever can open a dashboard or view sees the same totals as everyone else, so choose its people by who may know its totals ([Recommended setup](dashboard-views.md#recommended-setup-a-report-for-each-audience)). Single records, such as the rows of a Rows tile, need more ([Who can show records](#who-can-show-records)). **View** also lets people get those dashboards by email themselves, where that is turned on ([Setting up email reports](email-reports-setup.md)). Seeing a dashboard or a view is enough to see the figures of its saved tiles, unless a developer declared another permission on the tile's data source or widget ([Data source permissions](#data-source-permissions)). A view can lock a filter, which needs only **Update** and is [not a permission](dashboard-views.md#a-lock-is-not-a-permission).

Typical roles:

| Role | Permissions |
|---|---|
| Reads reports | View, Marketing data |
| Builds dashboards | View, Create, Update, Delete, Marketing data |
| Works with leads | The above, plus Export |

## Keep a dashboard to one workspace

A dashboard is **Shared** or belongs to a [workspace](https://docs.kentico.com/documentation/developers-and-admins/configuration/users/role-management/workspaces). The switcher above the list decides where a new dashboard goes, and **Move** changes it later ([Dashboards › Move a dashboard to another workspace](dashboards.md#move-a-dashboard-to-another-workspace)). Dashboards made under **All dashboards** are shared.

To open a dashboard of a workspace that is set to **Everyone with View**, a role needs both of these permissions:

- It needs the **View** permission of the **Dashboards** application.
- It needs the **View** permission in that workspace for **Content hub** or for **Forms**. Either one is enough.

For a dashboard or view set to **Only these roles and users**, the chosen people and administrators don't need access to the workspace.

Dashboards has no workspace permissions of its own, and Role management doesn't mention dashboards beside the permissions of Content hub and Forms. Keep in mind that granting **View** there also opens the workspace's dashboards. Administrators can open every dashboard.

For anyone else the dashboard isn't in the list, and a link to it answers "This dashboard no longer exists", as if it had been deleted.

A workspace hides the dashboard, not its data. Someone who can't open it can still build a tile on the same data source elsewhere. To protect the data, use the [data source permissions](#data-source-permissions).

Xperience doesn't let you delete a workspace that has dashboards. Delete the dashboards first, or move them.

## Data source permissions

Each data source and custom widget can require a permission of the **Dashboards** application; without it, a role can't use the data source or widget:

- It isn't offered in the **Add tile** dialog.
- Its tiles are left out of the dashboard for them, with the title, and load nothing, even when another user's result is cached ([What a person without the permission sees](#what-a-person-without-the-permission-sees)).

| Data sources | Permission they require |
|---|---|
| The data sources that come with the library: Contacts (Profiles), Activities, Form submissions, Orders, Products sold, Emails, Members and Content items | **Marketing data** |
| Your developers' data sources and widgets | **View**, unless the developer chose another. Ask your developers. |

**Marketing data** is needed to add these tiles and to change their data; to see a saved tile it isn't. Whoever can see the dashboard or view sees its saved tiles. A permission a developer declared still applies when viewing ([Views of a dashboard › What seeing a dashboard opens](dashboard-views.md#what-seeing-a-dashboard-opens)).

A tile about a form also needs access to the form's workspace (**View** for the **Forms** application there) to add it or change its form. The **Form submissions** data source always checks it. For your own data sources it depends on whether the developer built them to. Viewing its figures doesn't need it; seeing its submissions does. A **Content items** tile needs access to everything it reads too ([Data sources that come with the library › Who can add a Content items tile](built-in-data-sources.md#who-can-add-a-content-items-tile)). A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access.

The library's **Form** filter offers every form to everyone who can see the filter, whatever workspace the form is in. Choosing a form shows its totals, not its submissions. Adding a tile about a form, or choosing its form, still takes access to the form's workspace. A developer can limit which forms a person gets ([Filters › Limit what a person may see](filters.md#limit-what-a-person-may-see)).

Your developers can also limit which countries, channels or other filter values each person sees ([Filters › Limit what a person may see](filters.md#limit-what-a-person-may-see)). A limit narrows only the tiles that apply that filter, and a tile doesn't say that it is limited, so two people can see different numbers in it.

**Contacts** and **Activities** need only **Marketing data** to show their figures, which never hold a person's name or address. The records behind those figures do, and need more ([Who can show records](#who-can-show-records)).

### Detail rows and personal data

A [Rows](views.md#rows) tile can show personal data, such as the names and email addresses in a form's submissions. Seeing the tile isn't enough to see its rows: they need the same permissions as the records behind a number, listed below. Someone without them sees the tile with "You don't have permission to see these records." and can't export it. **Export** decides who can take the rows out of Xperience.

A permission a developer adds for their own data source appears in **Role management** under the **Dashboards** application, next to the permissions above, with the name the developer gave it. Grant it like any other. In the example site, **Coffee sampler data** is one.

### Who can show records

Single records are the rows of a [Rows](views.md#rows) tile, its CSV export, and the [records behind a number](reading-a-dashboard.md#show-the-records-behind-a-number). People get them only when all of this is true:

- They can see the tile.
- They have the permission, which is **View** unless the developer chose another, in every application that the data source or widget names for its records.
- They have **View** in every workspace and channel that the tile reads.

Some data sources know which workspace or channel each record belongs to: of those that come with the library, **Form submissions**, **Content items** and **Emails**. For them, a person needs **View** in at least one, and gets the records of those they can view ([Detail rows › Filter records by workspace or channel](detail-rows.md#filter-records-by-workspace-or-channel)). Totals and charts still count every record, so they can be larger than the list. The records panel then says how many records you can't view ([Reading a dashboard › Show the records behind a number](reading-a-dashboard.md#show-the-records-behind-a-number)). Someone who can view none of the records a tile reads isn't offered **Show records**.

A data source or widget that names no permission for records offers them to nobody, not even to administrators. These are the data sources that come with the library:

| Data source | To see records, a role needs | The records |
|---|---|---|
| **Contacts** | **View** for **Contact management**; with Customer Data Platform, for **Profiles** instead | Created, first name, last name, email, country |
| **Members** | **View** for **Members** | Registered, user name, email, status, sign-in |
| **Orders** | **View** for **Orders**. The role sees all records or none. | Order date, number, customer, status, country, order value |
| **Form submissions** | **View** for **Forms** in the workspace of at least one form the tile reads. Only the submissions of those forms show. | The same as its Rows view |
| **Content items** | **View** in at least one workspace or channel the tile reads ([Channels](developer-permissions.md#channels)). Only the items of those show. | The same as its Rows view |
| **Activities** | The same as for **Contacts** | Logged, activity type, contact, page, form, channel |
| **Products sold** | **View** for **Orders** | Order date, order number, product, SKU, units, sales, status, country |
| **Emails** | **View** for at least one email channel. Only the emails of those channels show. Without email channels, nobody can see them. | Date sent, email, purpose, channel, and whether it was opened, clicked, bounced or unsubscribed from. Kentico doesn't record the recipient |

For **Contacts**, **Activities** and **Members**, names and email addresses show only in the records; there is no Rows view. The records panel can't be exported, and showing records writes no log entry. Dashboard emails, AIRA and the MCP server never get rows or records.

### What a person without the permission sees

A tile shows when the person can see the dashboard or the view it is on, and has the permission a developer declared for its data source or widget (anything except **Marketing data**). Workspace access and **Marketing data** aren't needed to view its figures ([Views of a dashboard](dashboard-views.md#what-seeing-a-dashboard-opens)). The permission for [single records](#who-can-show-records) is separate: without it, a Rows tile still shows, with a message instead of rows.

- **Readers.** The server doesn't send the tile, its title or its ID. Rows left empty close up; an empty space beside a visible tile stays, so put tiles meant for one audience in rows of their own. Filters used only by hidden tiles aren't offered. If nothing is left, the page says "There are no tiles for you on this dashboard".
- **People with Update.** In edit mode they see a box, **Hidden from you**, and can move, resize and remove the tile, but not open its **Properties**, export it or see its data ([Tile messages › Hidden from you](tile-messages.md#hidden-from-you)). Outside edit mode it's hidden for them too.
- **Dashboards listing.** The **Tiles** count column shows only to people with **Update**, because the number includes tiles hidden from the reader.
- **Email.** Each person's email leaves out the tiles they may not see ([Dashboards by email](email-reports.md#what-the-email-shows)).
- **AIRA.** The agent doesn't list or read tiles the person may not see ([Asking AIRA about dashboards](aira-agent.md)).
- **Data source no longer registered.** The tile still shows, with its title and "This data source is no longer available", because the permission it needed is unknown ([Tile messages](tile-messages.md#this-data-source-is-no-longer-available)).

## See who can't view a dashboard's tiles

When people can open a dashboard but a tile needs a permission a developer declared that they don't have, everyone who can edit it sees a warning bar with their number: "Some tiles are hidden from 3 users who can open this dashboard, because these tiles need a permission they don't have." With one person it says "1 user".

![The warning bar above a dashboard, with both messages and the View issues button](assets/images/permissions/missing-access.png)

Select **View issues** to open the **Access issues** panel. Under **Users who don't see every tile** it lists each user, the tiles hidden from them, and the permission they are missing. Grant it in **Role management**, or leave it if they shouldn't see that data.

- The **View issues** button appears only for people who can open the **Users** application. Other editors see the number, and the line "Someone who can open the Users application can see who."
- Administrators see every tile, and people without the application's **View** permission can't open the dashboard, so neither is counted. People who can't view the dashboard's workspace aren't counted either.
- The warning is updated when a tile is added, removed or saved. After changing a role, reload the dashboard.

## See who sees totals of data they can't view

Totals are the same for everyone, so people can see figures that count data they can't view themselves. Everyone who can edit the dashboard sees their number in the same warning bar: "3 users who can open this dashboard see totals of data they can't view, such as forms in another workspace." With one person it says "1 user".

Select **View issues**. Under **Users who see totals of data they can't view**, the panel lists each user and the tiles concerned. If they shouldn't see these totals, change who can see the dashboard on its **General** page, or give them a view whose filter is locked to the data they work with ([Recommended setup](dashboard-views.md#recommended-setup-a-report-for-each-audience)).

- As with the warning above, **View issues** appears only for people who can open the **Users** application, and administrators aren't counted.
- Only the workspaces and channels that a tile's data source or widget names in `GetWorkspaces` count, and every channel of a channel application that a data source with `InChannel` names for its records. Of the data sources that come with the library, **Form submissions** and **Content items** name them, and **Emails** counts every email channel, also with a purpose chosen ([Known limitations](known-limitations.md#permissions)). The **Marketing data** permission doesn't count.
- A view that locks a filter, a tile with a fixed filter value, and a developer's [limit](filters.md#limit-what-a-person-may-see) count only the data that is left. So a view locked to forms that its people can view gives no warning. A view that **Opens with chosen values** doesn't help, because people can change them.
- A tile the person can't see at all isn't counted here.

## Audit of exports

Every export and every refused export is logged at the Information level under the category `XperienceCommunity.Reporting.Export.TileExporter`:

| Event | Holds |
|---|---|
| `TILE_EXPORTED` | It holds the user's ID, the dashboard's and the tile's ID, the data source's identifier, the range and the number of rows. |
| `TILE_EXPORT_REFUSED` | It holds the user's ID, the dashboard's and the tile's ID, and why the export was refused. |

The data itself is never logged. A user without the **Export** permission has no button, and a request made some other way is refused by Xperience before it reaches the library, so it isn't in this log.

Xperience's **Event log** application shows these entries only when the category is let through. A developer adds it in `appsettings.json`, next to the categories that are there already:

```json
{
  "Logging": {
    "XperienceEventLog": {
      "LogLevel": {
        "XperienceCommunity.Reporting.Export": "Information"
      }
    }
  }
}
```

Without it, the entries are only in the site's other logs, such as the console or your log service.

### Related pages

- [Exporting](exporting.md)
- [Permissions in code](developer-permissions.md)
