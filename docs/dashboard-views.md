---
title: Views of a dashboard
parent: Marketers
nav_order: 35
---

# Views of a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Show each group of people only the tiles meant for them, in an arrangement of its own, from one master dashboard. You need the application's **Update** permission to make views, and **Manage access** to choose who a view is for. Don't confuse this with the [views of a tile](views.md), such as Number or Line.

![The New view panel with a name, tiles and a role chosen](assets/images/dashboard-views/new-view.png)

## How views work

A view is a named selection of the dashboard's tiles, for roles, users or both, with its own layout.

- The dashboard stays the master. Titles, data and settings belong to the tile, not to the view. If you open **Properties** from a view and change a tile, it changes everywhere.
- People who are in one or more views get only the tiles of those views. That holds on the page and in exports. Email reports, and the tiles AIRA lists, follow the first of their views.
- They start on the first of their views, in the order you set. A **View** drop-down appears for them when they are in more than one.
- People who are in no view see the whole dashboard, unless the dashboard is open [only to people in a view](#only-people-in-a-view).
- On a dashboard open to everyone with access, people with **Update** always see everything. They start on the whole dashboard and can open every view, so they aren't listed under **Users**.
- Unless the dashboard is open [only to people in a view](#only-people-in-a-view), a view does not grant access to data. A tile still needs the permission of its data source and **View** in the workspaces it reads ([Permissions › Data source permissions](permissions.md#data-source-permissions)). A tile someone may not see stays hidden from them, even when it is in their view.

## Make a view

1. Select **Edit dashboard**. In edit mode you see **New view** beside the **View** drop-down.
2. Select **New view**. The **New view** panel opens on the right.
3. Fill it in:

   | Field | What it does |
   |---|---|
   | **Name** | Required. Names must be different within a dashboard. |
   | **Tiles** | The tiles the view shows. Choose at least one. |
   | **Roles** | Everyone in these roles gets the view. |
   | **Users** | These people get the view. People who can edit the dashboard aren't listed. |
   | **Order** | Where the view comes in the list, such as "2 of 2". Someone in more than one view starts on the first of them. Shown when there is more than one view. |

4. Select **Apply**. **Apply** stays unavailable until the view has a name and a tile.
5. Select **Save** in the header when you are done.

The tiles you chose are packed without gaps, in the dashboard's reading order, and the page switches to the new view. Choose **Roles** and **Users** only if you have **Manage access**. Without roles or users, the view is only for people who can edit the dashboard, and the drop-down says "(for nobody yet)" beside its name.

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
- **Manage access** is needed to choose its people, and to delete a view that has people.
- Saving is refused if who the views are for changed since you started and you don't have **Manage access**. The message says to select **Cancel** and go on from the saved dashboard.

## Tiles in no view

A tile you add to the dashboard is in no view until you choose it. While a dashboard has views, edit mode on the whole dashboard marks such a tile **In no view**.

![The whole dashboard in edit mode, with In no view under the tiles that no view contains](assets/images/dashboard-views/in-no-view.png)

Someone who is in a view never sees a tile that is in none of theirs, unless they can edit the dashboard. Removing a tile from the dashboard removes it from every view.

## Only people in a view

By default **Everyone with access** can open the dashboard, and people in no view see all of it. In edit mode, a drop-down on the right of the **View** row, **Who can open this dashboard**, lets you choose **Only people in a view** instead.

![The edit-mode header with Who can open this dashboard set to Only people in a view](assets/images/dashboard-views/who-can-open.png)

The choice takes effect on **Save**, like every other change. It needs the **Manage access** permission: without it the drop-down is disabled, and a save that would change it is refused.

With **Only people in a view**:

- Only the people of its views, by role or by user, and administrators can open the dashboard. Everyone still needs the **View** permission of the **Dashboards** application.
- Anyone else doesn't see it in the list, and its address says "This dashboard no longer exists." That includes editors who are in no view.
- In the **Users** list of a view, editors are listed too, because they also have to be in a view to open the dashboard. Once in one, they still get the whole dashboard and every view. Administrators aren't, because they can open every dashboard.

![The panel of a view on a dashboard that only people in a view can open](assets/images/dashboard-views/view-panel-views-only.png)

### What being in a view opens

Being in a view opens its tiles without the **Marketing data** permission, and without access to the workspaces the tiles read or to the dashboard's workspace. Choosing people here is the consent that lets them see this data.

- A permission a developer declared for a custom widget or data source still has to be granted ([Permissions in code](developer-permissions.md#what-is-checked-and-when)).
- Tiles outside the person's views stay closed, unless an editor has the tile's own permissions.
- **Export** still needs the **Export** permission.
- Emails follow the same rule: a subscriber in no view gets nothing, and someone in a view gets that view's tiles.
- In edit mode a tile you can't see yourself says **Hidden from you** and "You don't have permission to see this data. It shows to the people of the views it is in." ([Tile messages](tile-messages.md#hidden-from-you)).

### What you can share

You can only share what you can see through your own permissions. Being in a view yourself doesn't count. **Save** is refused with "You can only share tiles whose data you can see yourself. Take these out of the views, or undo your changes to them:" and the tiles' titles. This applies when you switch to **Only people in a view**, add a tile to a view, change a tile's data, or add people to a view. What was shared before doesn't block other changes.

You also can't lock yourself out. If you aren't an administrator and aren't in a view, **Save** is refused with "Only people in a view can open this dashboard, and you aren't in one, so you would lose access to it. Add yourself to a view first."

## When roles, users or views go away

If a role or a user is deleted, or a view is deleted, the people who were in it see the whole dashboard again, unless they are in another view. On a dashboard that only people in a view can open, they can't open it at all. Check who is left before you delete a view or a role.

## Views and other pages

- **Warning for editors.** "Some tiles are hidden from N users" counts only tiles in a person's own views ([Permissions › See who can't view a dashboard's tiles](permissions.md#see-who-cant-view-a-dashboards-tiles)).
- **Tables.** Views are stored in the `XperienceReporting_View` table and are deleted with the dashboard.
- **Continuous integration.** Views and their tiles, and the choice **Only people in a view**, move between environments, their people don't. Choose roles and users again on each environment ([Deployment](deployment.md)).
- **AIRA.** It lists the dashboard by the same rule, and refuses to copy a tile from a dashboard that only people in a view can open ([Asking AIRA about dashboards](aira-agent.md)).
- **MCP server and C# export.** They don't show or create views, and the code for such a dashboard opens it to everyone with access to its workspace. Replacing a dashboard through the MCP server keeps its views. A tile stays in them when its data source and title are the same ([Building dashboards with a coding agent](mcp-server.md)).

### Related pages

- [Building a dashboard](building-a-dashboard.md)
- [Reading a dashboard](reading-a-dashboard.md#views-of-a-dashboard)
- [Permissions](permissions.md)
