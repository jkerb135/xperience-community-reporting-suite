---
title: Views of a dashboard
parent: Marketers
nav_order: 35
---

# Views of a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Show each group of people only the tiles meant for them, in an arrangement of its own, from one master dashboard. You need the application's **Update** permission to make views, and **Manage access** to choose who can see them. Don't confuse this with the [views of a tile](views.md), such as Number or Line.

![The New view panel with a name, tiles and a role chosen](assets/images/dashboard-views/new-view.png)

## How views work

A view is a named selection of the dashboard's tiles, with its own layout and its own setting for [who can see it](#who-can-see-this).

- The dashboard stays the master. Titles, data and settings belong to the tile, not to the view. If you open **Properties** from a view and change a tile, it changes everywhere.
- Someone switches between everything they may see: the whole dashboard and the views that are open to them. The **View** drop-down appears when there is more than one choice.
- They start on the first view that lists them, by user or by role, in the order you set. If no view lists them, they start on the whole dashboard, and if they can't see that, on the first view they can see.
- A view does not keep people to it. To keep people to their view, restrict the whole dashboard to the people who may see all of it ([Who can see this](#who-can-see-this)).
- People with **Update** who can see the whole dashboard see every view and start on the whole dashboard.
- Seeing a view is enough to see the data of its saved tiles. See [What seeing a dashboard opens](#what-seeing-a-dashboard-opens).

## Make a view

1. Select **Edit dashboard**. In edit mode you see **New view** beside the **View** drop-down.
2. Select **New view**. The **New view** panel opens on the right.
3. Fill it in:

   | Field | What it does |
   |---|---|
   | **Name** | Required. Names must be different within a dashboard. |
   | **Tiles** | The tiles the view shows. Choose at least one. |
   | **Who can see this** | **Everyone with View** (the default) or **Only these roles and users**. Shown with **Manage access**. |
   | **Roles** | Everyone in these roles can see the view. Shown with **Only these roles and users**. |
   | **Users** | These people can see the view. Administrators aren't listed, because they always see everything. Shown with **Only these roles and users**. |
   | **Order** | Where the view comes in the list, such as "2 of 2". Someone listed on more than one view starts on the first of them. Shown when there is more than one view. |

4. Select **Apply**. **Apply** stays unavailable until the view has a name and a tile.
5. Select **Save** in the header when you are done.

The tiles you chose are packed without gaps, in the dashboard's reading order, and the page switches to the new view. Choose who can see the view only if you have **Manage access**. A new view by someone with it starts as **Everyone with View**. A view added without it is for administrators only until someone with **Manage access** chooses, and the drop-down says "(administrators only)" beside its name for editors. A view set to **Only these roles and users** with nobody chosen is for administrators only too.

Everything you do with views goes to your own unsaved copy, like any change in edit mode. **Save** and **Cancel** cover it ([Building a dashboard › Save or cancel your changes](building-a-dashboard.md#save-or-cancel-your-changes)).

## Arrange a view

Choose the view in the **View** drop-down. The tiles of the view show on their own grid.

![A dashboard in edit mode with the Sales view chosen, View settings and New view beside the drop-down](assets/images/dashboard-views/view-chosen.png)

Move and resize them as usual ([Building a dashboard › Move and resize tiles with the mouse](building-a-dashboard.md#move-and-resize-tiles-with-the-mouse)); this changes only the view's layout.

- A tile you choose later takes the first free spot.
- **Remove** on a tile in a view takes it out of that view only. It stays on the dashboard, and the dialog says so.
- Below the tiles the strip reads **Choose tiles for this view** instead of **Add tile**. It opens the view's panel so you can choose more tiles.

## Change or delete a view

Choose the view and select **View settings**. The panel has the same fields, with **Apply** and **Delete view**.

- You can rename a view, choose its tiles and arrange it with **Update** alone.
- **Manage access** is needed to change who can see it, and to delete a view that anyone but administrators can see.
- Saving is refused if who can see the dashboard or its views changed since you started and you don't have **Manage access**. The message says to select **Cancel** and go on from the saved dashboard.

## Tiles in no view

A tile you add to the dashboard is in no view until you choose it. While a dashboard has views, edit mode on the whole dashboard marks such a tile **In no view**.

![The whole dashboard in edit mode, with In no view under the tiles that no view contains](assets/images/dashboard-views/in-no-view.png)

Someone who can see only a view never sees a tile that is in none of the views they can see. Removing a tile from the dashboard removes it from every view.

## Who can see this

The whole dashboard and every view each have one setting, **Who can see this**:

| Choice | Who sees it |
|---|---|
| **Everyone with View** (default) | Everyone with the **View** permission of the **Dashboards** application. If the dashboard belongs to a workspace, they also need access to that workspace: **View** in the **Content hub** or **Forms** application there. |
| **Only these roles and users** | The roles and users you choose, and administrators. Workspace access doesn't matter for them. They still need **View** for **Dashboards**. |

**Only these roles and users** with nobody chosen means administrators only.

Every dashboard starts as **Everyone with View**. Until you restrict it, its data shows to every role with **View**, also contact details in a [Rows](views.md#rows) tile. Restrict the dashboard, or the views, before you give **View** to a wider group.

### Choose who can see it

You need **Manage access**.

1. Select **Edit dashboard**.
2. On the whole dashboard, select **Who can see this** in the header. The panel **Who can see the whole dashboard** opens. For a view, choose the view and select **View settings**, or use **New view**.
3. Choose **Everyone with View** or **Only these roles and users**. With the second, choose **Roles** and **Users**.
4. Select **Apply**, then **Save**. Like every change in edit mode, it takes effect on **Save**.

![The Who can see the whole dashboard panel with Only these roles and users and a role chosen](assets/images/dashboard-views/who-can-see-this.png)

Someone who can see nothing of a dashboard can't open it and doesn't see it in the list. Its link says "This dashboard no longer exists."

### Edit rights

Editing a dashboard, including its **General** page, moving it and deleting it, needs the matching permission (**Update**, **Delete**) and seeing the whole dashboard. Someone with **Update** who can only see a view is a viewer there. People who can edit see every view and start on the whole dashboard.

### What seeing a dashboard opens

Seeing a dashboard or a view is enough to see the data of its saved tiles. Choosing who can see it is the consent to show them this data.

- Viewers don't need **Marketing data**, nor **View** in the workspaces a tile reads, such as **Forms**.
- A permission a developer declared on a data source or widget (anything except **Marketing data**) is still needed, and the tile stays hidden without it ([Permissions in code](developer-permissions.md#what-is-checked-and-when)).
- **Export** is still needed to export.
- Emails follow the same rules, from the view the person starts on.
- A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access.

### What you can share

Marketing data and workspace access are needed to add a tile, to change its data in **Properties**, and to put it on another view. **Save** is refused otherwise with "You can only add or change tiles whose data you can see yourself. Take these out, or undo your changes to them:" and the tiles' titles. What is published already never blocks saving other changes.

You also can't lock yourself out. If a save would leave you unable to see the whole dashboard, **Save** is refused with "You aren't among the roles and users who can see the whole dashboard, so you couldn't edit it anymore. Add yourself first."

In edit mode a tile you can't see yourself says **Hidden from you** ([Tile messages](tile-messages.md#hidden-from-you)). You meet it for a tile with a developer's permission, or for your own unsaved tile whose data you can't see.

## When roles, users or views go away

If a role or a user is deleted, the people who were listed lose what only that listing gave them. If a view is deleted, its viewers go on with the whole dashboard or the other views they can see. If nobody is left on a restricted dashboard, only administrators see it. Check who is left before you delete a view or a role.

## Views and other pages

- **Warning for editors.** "Some tiles are hidden from N users" counts only tiles with a permission a developer declared, and only for the people who can see them ([Permissions › See who can't view a dashboard's tiles](permissions.md#see-who-cant-view-a-dashboards-tiles)).
- **Tables.** Views are stored in the `XperienceReporting_View` table and are deleted with the dashboard.
- **Continuous integration.** Views and their tiles, and the choice **Only these roles and users**, move between environments, their people don't. A restricted dashboard or view arrives for administrators only, so choose roles and users again on each environment ([Deployment](deployment.md)).
- **AIRA.** It lists what the person can see, and refuses to copy a tile from a restricted dashboard, or one whose data the person couldn't see on their own ([Asking AIRA about dashboards](aira-agent.md)).
- **MCP server and C# export.** They don't show or create views, and the code for a restricted dashboard doesn't say who can see it, so it creates one for everyone who can open Dashboards and has access to its workspace. Replacing a dashboard through the MCP server keeps its views. A tile stays in them when its data source and title are the same ([Building dashboards with a coding agent](mcp-server.md)).

### Related pages

- [Building a dashboard](building-a-dashboard.md)
- [Reading a dashboard](reading-a-dashboard.md#views-of-a-dashboard)
- [Permissions](permissions.md)
