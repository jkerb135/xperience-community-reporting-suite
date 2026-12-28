---
title: Views of a dashboard
parent: Marketers
nav_order: 35
---

# Views of a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Show each group of people only the tiles meant for them, in an arrangement of its own, from one master dashboard. You need the application's **Update** permission to make views, and **Manage access** to choose who can see them: in the **New view** panel for a new view, and on the dashboard's **General** page after that. Don't confuse this with the [views of a tile](views.md), such as Number or Line.

![The New view panel with a name, two tiles and a role chosen](assets/images/dashboard-views/new-view.png)

## How views work

A view is a named selection of the dashboard's tiles, with its own layout, its own [filter values](#filters-in-a-view) and its own setting for [who can see it](#who-can-see-this).

- The dashboard stays the master. Titles, data and settings belong to the tile, not to the view. If you open **Properties** from a view and change a tile, it changes everywhere.
- Someone switches between everything they may see: the whole dashboard and the views that are open to them. The **View** drop-down appears when there is more than one choice.
- They start on the first view that lists them, by user or by role, in the order you set. If no view lists them, they start on the whole dashboard, and if they can't see that, on the first view they can see.
- A view does not keep people to it. To keep people to their view, restrict the whole dashboard to the people who may see all of it ([Who can see this](#who-can-see-this)).
- People with **Update** who can see the whole dashboard see every view and start on the whole dashboard.
- Seeing a view is enough to see the data of its saved tiles. See [What seeing a dashboard opens](#what-seeing-a-dashboard-opens).

## Make a view

1. Select **Edit dashboard**.
2. Open the drop-down of the **Save** button in the header and select **New view**. The **New view** panel opens on the right.
3. Fill it in. In **Tiles**, **Roles** and **Users** you [choose several options from a list](reading-a-dashboard.md#choose-several-values-from-a-list); "None chosen" shows while a field is empty.

   | Field | What it does |
   |---|---|
   | **Name** | You must enter a name, and names must be different within a dashboard. |
   | **Tiles** | This field sets which tiles the view shows. Choose at least one. |
   | **Who can see this** | Choose **Everyone with View** (the default) or **Only these roles and users**. The panel shows this field to people with **Manage access** until the view is saved. After that, you choose it on [General](#choose-who-can-see-it). |
   | **Roles** | Everyone in these roles can see the view. The field appears when you choose **Only these roles and users**. |
   | **Users** | These people can see the view. Administrators aren't listed, because they always see everything. The field appears when you choose **Only these roles and users**. |
   | **Order** | This field sets where the view comes in the list, such as "2 of 2". Someone listed on more than one view starts on the first of them. The field is shown when there is more than one view. |

4. Select **Apply**. **Apply** stays unavailable until the view has a name and a tile. The page then shows the new view, where you can [choose what it does with each filter](#filters-in-a-view).
5. Select **Save** in the header when you are done.

The tiles you chose are packed without gaps, in the dashboard's reading order, and the page switches to the new view. Only someone with **Manage access** can choose who can see the view. A new view by someone with it starts as **Everyone with View**. Until someone with **Manage access** chooses, a view added without it can be seen only by administrators and people who can edit the dashboard, and the drop-down says "(editors only)" beside its name for editors. A view set to **Only these roles and users** with nobody chosen is the same.

The view goes to your own unsaved copy, like any change in edit mode. It exists for others only after **Save**, and **Revert to published** discards it ([Building a dashboard › Save or cancel your changes](building-a-dashboard.md#save-or-cancel-your-changes)). Who can see a saved view isn't part of the unsaved copy.

### Save the filters you're using as a view

While a filter is in use, the [Applied filters bar](reading-a-dashboard.md#applied-filters) has **Save as view** for people with **Update**. It enters edit mode and opens the **New view** panel, which is already filled in:

- **Tiles:** The tiles you see on the dashboard or view you are on are chosen.
- **Filters:** Each filter in use is set to **Opens with chosen values**, with the values in use. A filter that the current view locks is set to **Locked to chosen values**, and one that the current view leaves out stays left out. A filter that you cleared, but that the dashboard [opens with values of](dashboards.md#values-the-dashboard-opens-with), is set to **Opens with all values**. The panel names the filters in one line, for example "The view starts with the filters in use: Country: Germany."

Enter a **Name**, change the tiles if you like, select **Apply**, then **Save**. To change what the view does with its filters, for example to lock it to the values, select the link **Apply and set what the view does with its filters** instead of **Apply**. It applies the view and opens the panel [Filters of the view](#filters-in-a-view). If you have unsaved changes, they open with edit mode, and **Save** publishes them too.

## Arrange a view

Choose the view in the **View** drop-down. The tiles of the view show on their own grid.

![A dashboard in edit mode with the Sales view chosen and View settings beside the drop-down](assets/images/dashboard-views/view-chosen.png)

Move and resize them as usual ([Building a dashboard › Move and resize tiles with the mouse](building-a-dashboard.md#move-and-resize-tiles-with-the-mouse)); this changes only the view's layout.

- A tile you choose later takes the first free spot.
- **Remove** on a tile in a view takes it out of that view only. It stays on the dashboard, and the dialog says so.
- Below the tiles the strip reads **Choose tiles for this view** instead of **Add tile**. It opens the view's panel so you can choose more tiles.

## Change or delete a view

Select **Edit dashboard**, choose the view and select **View settings**. The panel has the name, tiles and order, with **Apply** and **Delete view**. For a saved view it says "Who can see this view is chosen on the dashboard's General page." For a view you haven't saved yet, it still has **Who can see this**. The filters of a view have [a panel of their own](#filters-in-a-view).

- You can rename a view, choose its tiles and arrange it with **Update** alone.
- **Manage access** is needed to change who can see it, and to delete a view that anyone but administrators can see.
- Without **Manage access**, **Save** is refused if your changes would change who can see a view, for example when you replace the version of someone who added a view for some roles. The message says to select **Revert to published** and go on from the saved dashboard.

## Filters in a view

A view can set the dashboard's [filters](reading-a-dashboard.md#filter-the-whole-dashboard) for its people, so the German team opens on Germany, or a view for one website channel shows only that channel. A new view starts with the filters on the [dashboard's list](dashboards.md#choose-the-filters), and leaves them all open. You need **Update** to change that:

1. Select **Edit dashboard** and choose the view in the **View** drop-down.
2. Select **Filters of this view**, the round purple button with a funnel at the bottom left of the dashboard. While a view is chosen, the number on it says how many filters the view sets or leaves out. The panel **Filters of the view**, with the name of the view, opens on the right.
3. Open the section of a filter and choose what the view does with it. The panel has a section for each filter on the dashboard's list that one of the dashboard's tiles reads, and for each filter the view already does something with. The heading of a section says what is set.
4. Select **Apply**. The panel closes, and the view shows the result at once. **Apply** stays unavailable while a filter that needs a value has none.
5. Select **Save** in the header to give the change to everyone.

![The panel Filters of the view Ohio: Order status opens with Pending, Country is not in this view, and the field Add filter to this view is below them](assets/images/dashboard-views/view-filters.png)

A section offers these choices:

| Choice | What the view does |
|---|---|
| **Open** (default) | The view sets nothing. People choose for themselves, starting with the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with), or at **All** when it has none. |
| **Opens with all values** | The view starts at **All**, although the dashboard opens with values. People can choose some. The panel offers this only for a filter that the dashboard opens with values of. |
| **Opens with chosen values** | The view starts with your values. People can choose others, or **All**. |
| **Locked to chosen values** | The view shows only your values. Nobody can choose others in this view, also not an editor. |
| **Not in this view** | The view doesn't have the filter. The **Filters** panel doesn't offer it, and selecting a chart item doesn't set it. The tiles show all values, as with **All**, unless a tile has fixed values of its own. The other views and the whole dashboard keep the filter. |

For **Opens with chosen values** and **Locked to chosen values**, a field appears under the choices: [choose at least one](reading-a-dashboard.md#choose-several-values-from-a-list) of the values the filter offers you. It reads "Choose at least one value" while empty. [Save as view](#save-the-filters-youre-using-as-a-view) fills these in from the filters in use.

- You don't need **Manage access** for this. Anyone who can edit the dashboard can also change or remove a lock.
- A filter on the dashboard's list that a view sets can't be removed from the list until the view stops setting it. **Not in this view** and **Opens with all values** don't prevent that. If the filter comes back to the list later, the view still leaves it out.
- To set a filter that isn't on the dashboard's list, choose it under **Add filter to this view**. It lists the other filters that the dashboard's tiles read, and starts the filter as **Locked to chosen values**. A lock works in this view although the dashboard doesn't have the filter, which suits a view for one team. The field is shown only while there is such a filter.
- When **Filter by any chart item** is off, a filter that isn't on the dashboard's list has the note "This dashboard doesn't have the filter. Only a lock has an effect.", and the panel offers only **Open** and **Locked to chosen values** for it.
- When a view opens with values of a filter that isn't on the dashboard's list, the **Filters** panel offers that filter in this view, so people can change the values.
- The whole dashboard can't lock a filter. While **Whole dashboard** is chosen, the round button is called **Manage filters** and opens the [dashboard's list](dashboards.md#choose-the-filters), where you can also choose the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with). Outside edit mode, the button is called **Filter**, and everyone [chooses values](reading-a-dashboard.md#filter-the-whole-dashboard) with it.
- The settings reach only the tiles that read the filter. A tile that doesn't shows everything, and says [Not filtered by](reading-a-dashboard.md#not-filtered-by) and the filter's name.
- A tile with its own [ignored filters or fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) doesn't follow what a view opens with. A lock still reaches it. So a filter that every tile ignores or fixes is still listed here, though the **Filters** panel offers it only in a view that locks it.

### What people see

- With **Opens with chosen values**, the values are chosen in the **Filters** panel and can be changed. When someone opens another view, their choices for the filters that view opens with are reset to the view's values, and a choice with a value the view doesn't offer them is dropped. Their other choices stay, also choices over the values the dashboard opens with.
- With **Locked to chosen values**, the panel shows the values as text with "Set by this view.", with no field to change them, and selecting a [chart item](reading-a-dashboard.md#filter-by-selecting-a-chart-item) doesn't set that filter.
- With **Not in this view**, people see no sign of the filter. What they chose for it elsewhere on the dashboard is kept and counts again when they open another view. The library ignores a value that is sent to the server for this view in another way.
- A filter that isn't on the dashboard's list is still named in the views that lock it, because the lock narrows the numbers.
- [Exports](exporting.md), printouts, [emails](email-reports.md#what-the-email-shows) and [AIRA](aira-agent.md) follow the same settings. An email uses the view its reader starts on.
- The view's people see the names of its values, and their data, even when a filter of your developers wouldn't offer them those values. A developer's [limit](filters.md#limit-what-a-person-may-see) still applies.
- If a value is deleted later, the view keeps it and it matches nothing. A view locked only to deleted values shows no data.

### Which value wins

For each filter, the library goes through these rules in order and uses the first one that applies:

1. The view's locked values count first, also when the dashboard doesn't have the filter or the tile ignores it. A tile with fixed values uses only the values that are in both.
2. Next comes the tile's [own rule](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values): its fixed values, or **All** when it ignores the filter.
3. The filter is **All** when the view leaves it out, or when it isn't on the dashboard's list and **Filter by any chart item** is off.
4. Otherwise, what the reader chose counts, including **All**. In an email, that is what the subscription saved, for filters on the dashboard's list.
5. Then come the values the view opens with.
6. For a filter that the view leaves **Open**, and on the whole dashboard, the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with) come next. A view set to **Opens with all values** skips them.
7. When none of these applies, the filter is **All**.

Last, a developer's [limit](filters.md#limit-what-a-person-may-see) keeps only the values the reader may see. If none is left, the tile says [None of this data is available to you](tile-messages.md#none-of-this-data-is-available-to-you). It never falls back to **All**.

### A lock is not a permission

A lock narrows what one view shows. Someone who can also see the whole dashboard, or another view, sees all the data there. To keep data from people, [restrict](#who-can-see-this) the whole dashboard and let them see only views that are locked, or have a developer add a [filter limit](filters.md#limit-what-a-person-may-see) or a [permission](developer-permissions.md#require-a-permission). And check that every tile in the view reads the locked filter. A tile's ignored filters and fixed values aren't a permission either.

## Tiles in no view

A tile you add to the dashboard is in no view until you choose it. While a dashboard has views, edit mode on the whole dashboard marks such a tile **In no view**.

![The whole dashboard in edit mode, with In no view under the tiles that no view contains](assets/images/dashboard-views/in-no-view.png)

Someone who can see only a view never sees a tile that is in none of the views they can see. Removing a tile from the dashboard removes it from every view.

## Who can see this

The whole dashboard and every view each have one setting, **Who can see this**:

| Choice | Who sees it |
|---|---|
| **Everyone with View** (default for a new view) | Everyone with the **View** permission of the **Dashboards** application can see it. If the dashboard belongs to a workspace, they also need access to that workspace: **View** in the **Content hub** or **Forms** application there. |
| **Only these roles and users** (default for a new dashboard) | The roles and users you choose can see it, and so can administrators. Workspace access doesn't matter for them. They still need **View** for **Dashboards**. |

**Only these roles and users** with nobody chosen means administrators only.

A dashboard made in the admin, also one you ask [AIRA](aira-agent.md#create-a-dashboard) to create, starts as **Only these roles and users**, with you, its creator, already chosen. An administrator isn't listed, because administrators always see everything. If you create a dashboard without **Manage access**, only you and administrators can see it. A [clone](dashboards.md#clone-a-dashboard) keeps the setting of its original.

Some dashboards start for administrators only, until someone chooses people on **General**:

- The library creates the [first dashboard](dashboards.md#the-first-dashboard) this way.
- A dashboard made by the [MCP server](mcp-server.md) starts this way.
- A dashboard created in code starts this way when [`IsRestricted`](provisioning-dashboards.md) is set to true. Without it, a dashboard created in code is for **Everyone with View**.

A new view starts as **Everyone with View**, when you have **Manage access**. That includes people who can't see the whole dashboard, so choose the view's people before you save it.

### Choose who can see it

You need **Manage access**, and **Update** to open the dashboard's **General** page.

1. Open the dashboard and select **General** in the menu on the right.
2. Find the section **Access to the whole dashboard**, or **Access to the view “Name”** for a view. Each saved view has its own section, and you can collapse each one.
3. Under **Who can see this**, choose **Everyone with View** or **Only these roles and users**. With the second, choose in the **Roles** and **Users** fields.
4. Select **Save**.

![The General page with Only these roles and users and the Dashboards viewer role under Access to the whole dashboard](assets/images/dashboard-views/access-on-general.png)

The change applies at once. It isn't part of the dashboard's unsaved changes, so saving or reverting them never alters it.

- A view you haven't saved yet has no section. Choose its people in the [New view panel](#make-a-view) or its **View settings**.
- The **New dashboard** form has the section for the whole dashboard. There you need **Create** and **Manage access**.
- Without **Manage access** the sections don't show, and saving **General** leaves who can see the dashboard and its views as it is.
- You can't lock yourself out. Unless you are an administrator, a choice that would leave you unable to see the whole dashboard is refused with "With this choice you couldn't see the whole dashboard anymore, so you couldn't edit it. Add yourself or one of your roles first." Nothing on the form is saved.

Someone who can see nothing of a dashboard can't open it and doesn't see it in the list. Its link says "This dashboard no longer exists."

### Edit rights

Editing a dashboard, including its **General** page, moving it and deleting it, needs the matching permission (**Update**, **Delete**) and seeing the whole dashboard. Someone with **Update** who can only see a view is a viewer there: **General** isn't in the menu, and the [list's row actions](dashboards.md#find-a-dashboard) are disabled. People who can edit see every view and start on the whole dashboard.

### What seeing a dashboard opens

Seeing a dashboard or a view is enough to see the figures of its saved tiles, within the view's [locked filters](#filters-in-a-view). Choosing who can see it is the consent to show them this data. Totals don't depend on each person's permissions: everyone who can open the dashboard or view sees the same totals.

- Viewers don't need **Marketing data**, nor **View** in the workspaces a tile reads, such as **Forms**.
- The **Form** filter offers them every form.
- Editors get a warning about people who see totals of data they can't view ([Permissions › See who sees totals](permissions.md#see-who-sees-totals-of-data-they-cant-view)).
- Single records are the exception. A Rows tile, its export and **Show records** need the permission for them, and access to the workspaces or channels they belong to ([Permissions › Who can show records](permissions.md#who-can-show-records)).
- A permission a developer declared on a data source or widget (anything except **Marketing data**) is still needed, and the tile stays hidden without it ([Permissions in code](developer-permissions.md#what-is-checked-and-when)).
- **Export** is still needed to export.
- Emails follow the same rules, from the view the person starts on.
- A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access.

### What you can share

Marketing data and workspace access are needed to add a tile, to change its data in **Properties**, and to put it on another view. **Save** is refused otherwise with "You can only add or change tiles whose data you can see yourself. Take these out, or undo your changes to them:" and the tiles' titles. What is published already never blocks saving other changes.

In edit mode a tile you can't see yourself says **Hidden from you** ([Tile messages](tile-messages.md#hidden-from-you)). You meet it for a tile with a developer's permission, or for your own unsaved tile whose data you can't see.

## Recommended setup: a report for each audience

Give each audience a report of its own, and give it only to people who may know its totals. A total never changes to fit a person's permissions, so a report means the same to everyone who reads it. Whoever shouldn't know a total isn't given the report. (A developer's [filter limit](filters.md#limit-what-a-person-may-see) is the exception: it does narrow the figures per person.)

For example, one master dashboard can serve two audiences:

| Report | What it is | Who can see it |
|---|---|---|
| **Marketing overview - All Data** | This report is the whole dashboard. | Choose **Only these roles and users**, with only the people who may know all totals. |
| **Marketing Report - Coffee Sample List** | This report is a view of the same dashboard, with the **Form** filter locked to the **Coffee Sample List** form. | Choose **Only these roles and users**, with the roles that work with that form. |

1. Name the dashboard **Marketing overview - All Data**, and [choose who can see it](#choose-who-can-see-it).
2. [Make a view](#make-a-view) called **Marketing Report - Coffee Sample List**. Choose the tiles that read the **Form** filter.
3. Under **Who can see this**, choose **Only these roles and users** and the roles that work with that form. Select **Apply**.
4. Select [**Filters of this view**](#filters-in-a-view), the round button at the bottom left. Open **Form**, choose **Locked to chosen values**, and choose **Coffee Sample List**. If the dashboard's list doesn't have **Form**, choose it under **Add filter to this view** first. Select **Apply**, then **Save**.

- Leave out tiles that don't read the **Form** filter, such as **Active contacts** and **New contacts by country**. A lock doesn't narrow them, so they would count everything.
- An **Activities** tile reads the **Form** filter only when its activity type is Form submission.
- The roles need **View** for **Dashboards**. To see the submissions themselves, not only the totals, they also need **View** for **Forms** in the form's workspace ([Who can show records](permissions.md#who-can-show-records)).

## When roles, users or views go away

If a role or a user is deleted, the people who were listed lose what only that listing gave them. If a view is deleted, its viewers go on with the whole dashboard or the other views they can see. If nobody is left on a restricted dashboard, only administrators see it. Check who is left before you delete a view or a role.

## Views and other pages

- **Warnings for editors.** "Some tiles are hidden from N users" counts only tiles with a permission a developer declared, and only for the people who can see them ([Permissions › See who can't view a dashboard's tiles](permissions.md#see-who-cant-view-a-dashboards-tiles)). A second warning counts the people who see [totals of data they can't view](permissions.md#see-who-sees-totals-of-data-they-cant-view).
- **Tables.** Views are stored in the `XperienceReporting_View` table and are deleted with the dashboard. Their filter settings are in its `ViewFilters` column, and each tile's [own filter rules](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) in the `TileFilters` column of `XperienceReporting_Tile`. The site adds both columns when it starts.
- **Clone.** A [copy of the dashboard](dashboards.md#clone-a-dashboard) gets the views with their filter settings.
- **Continuous integration.** Views, their tiles and filter settings, and the choice **Only these roles and users**, move between environments, but their people don't. Filter values move as stored, such as a country's or a channel's code name ([Deployment](deployment.md#what-to-check-after-the-move)). A restricted dashboard or view arrives for administrators only, so choose roles and users again on each environment ([Deployment](deployment.md)).
- **AIRA.** It lists what the person can see, and refuses to copy a tile whose data the person couldn't see on their own ([Asking AIRA about dashboards](aira-agent.md)).
- **MCP server and C# export.** They don't show or create views, and the code for a restricted dashboard doesn't say who can see it, so it creates one for administrators only. Replacing a dashboard through the MCP server keeps its views. A tile stays in them when its data source and title are the same ([Building dashboards with a coding agent](mcp-server.md)).

### Related pages

- [Building a dashboard](building-a-dashboard.md)
- [Reading a dashboard](reading-a-dashboard.md#views-of-a-dashboard)
- [Permissions](permissions.md)
