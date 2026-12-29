---
title: Building a dashboard
parent: Marketers
nav_order: 30
---

# Building a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add tiles to a dashboard, set what each one shows, and arrange them on the grid, the way you place widgets with Page Builder. Your changes stay yours until you select **Save**. You need the application's **Update** permission; without it the dashboard has no **Edit dashboard** button.

## Edit mode

1. Open the dashboard.
2. Select **Edit dashboard** in the top right, level with the breadcrumbs. The dashboard switches to edit mode: **Edit dashboard** is replaced by **Save**, which has a drop-down, an **Add tile** strip appears below the last tile, the free cells of the grid are drawn as dashed squares, and the round button at the bottom left, which is called **Filter** outside edit mode, becomes **Manage filters**.
3. Make your changes.
4. Select **Save** to publish them, or **Revert to published** in its drop-down to discard them ([Save or cancel your changes](#save-or-cancel-your-changes)).

The drop-down of **Save** has **New view**, and **View settings** appears beside the **View** drop-down once you choose a view. They make arrangements of the dashboard for roles and users ([Views of a dashboard](dashboard-views.md)). While a view is chosen, you edit that view: **Remove** takes a tile out of the view only, the **Add tile** strip reads **Choose tiles for this view**, and the round button at the bottom left opens the [filters of the view](dashboard-views.md#filters-in-a-view).

![The top of a dashboard in edit mode, with Save level with the breadcrumbs](assets/images/building-a-dashboard/edit-mode-header.png)

**Save** and its drop-down stay visible while you scroll. In a narrow window they sit beside the dashboard's title.

Nothing you do in edit mode changes the live dashboard. Every change goes to your own unsaved copy: moving, resizing, adding and removing tiles, adding and removing the dashboard's [filters](dashboards.md#choose-the-filters), and **Apply** in the properties panel. Everyone else, including email reports, AIRA and the MCP server, keeps getting the saved dashboard until you save.

In edit mode a tile at rest looks as it does when reading the dashboard. Point at a tile, or move the keyboard focus into it, and a purple bar appears along its top edge, as on a Page Builder widget:

| Part of the bar | What it does |
|---|---|
| Drag grip (⋮) | Drag this part to move the tile. The title of the tile is beside it. |
| **Properties** (cogwheel) | This button opens the tile's properties panel. |
| **Add filter** (funnel) | This button adds a filter that the tile can follow to the whole dashboard ([Dashboards › Add a filter from a tile](dashboards.md#add-a-filter-from-a-tile)). A [text tile](#add-a-text) doesn't have it. |
| **Export CSV** (down arrow) | This button exports the tile's data ([Exporting](exporting.md)). A [text tile](#add-a-text) doesn't have it. |
| **Remove** (bin) | This button removes the tile. |

![Edit mode with the bar of the Submissions by form tile, white icons on purple, and the round Manage filters button with the number 5 at the bottom left](assets/images/building-a-dashboard/edit-mode.png)

The tile also gets an outline and a resize grip in its bottom-right corner; every edge and corner of the tile can be dragged to resize it.

### Tiles hidden from you

A tile shows only to people who can see the dashboard or view it is on and who have the permission a developer declared for its data source or widget ([Permissions › Data source permissions](permissions.md#data-source-permissions)). In edit mode you may meet a tile you lack that for, or your own unsaved tile whose data you can't see. It shows **Hidden from you** and "You don't have permission to see this data. The tile shows only to people who have it."

![A tile in edit mode that says Hidden from you](assets/images/tile-messages/hidden-from-you.png)

You can still move, resize and remove it, so that you don't break the layout of people who see it. Its bar has no **Properties**, no **Add filter** and no **Export CSV**, and it shows no data. Outside edit mode the tile is left out for you, as for everyone else without the permission ([Tile messages › Hidden from you](tile-messages.md#hidden-from-you)).

For people who don't see a tile, a row left empty closes up. An empty space beside a tile they do see stays. Put tiles meant for one audience in rows of their own, so nobody is left with gaps.

## Add a tile

1. In edit mode, select **Add tile**, the dashed strip below the last tile. On an empty dashboard the button is in the middle of the page. The **Add tile** dialog opens.
2. Find what you want to show. Finished tiles come first:
   - **Audience**, **Website**, **Forms**, **Store**, **Email**, **Members**, **Content** and any headings your developers added: These headings hold ready-made tiles. They show data as soon as you add them, and you can change them afterward like any other tile.
   - **Widgets**: This heading holds [**Text**](#add-a-text), for words of your own, and tiles your developers programmed for something special, such as a funnel. These tiles have no view to choose.
   - **Build your own**: This heading holds data that you can show in any view that fits it. Choose one when no finished tile shows what you need.

   Type in **Search** to narrow the cards by name, description and heading.
3. Select a card, then **Add tile**.

![The Add tile dialog with ready-made tiles under Audience, Website, Forms and Store](assets/images/building-a-dashboard/add-tile-dialog.png)

The tile goes to your unsaved copy; it is on the live dashboard once you save. It is added at the first free spot of the grid that fits it, scanning from the top row down and each row from left to right, gaps between tiles included. It gets the size chosen for it (4 columns by 3 rows unless a developer chose otherwise), and its title is the card's name. A tile from **Build your own** shows **Configure this tile** until you set its properties, and so does a new **Text** tile until it has a text.

To choose the place yourself, point at free space on the grid in edit mode. A dashed **Add tile** box marks the space, as the **Add tile** strip does below the tiles; click it and pick a card as above. The tile goes there, in its usual size or as large as the space allows. If the space is smaller than the tile's minimum size, the tile goes to the first free spot instead. Tiles already on the dashboard don't move.

The dialog lists only what you may use: a tile whose permission your role doesn't have isn't offered, and neither is one that doesn't work with your site's marketing setup ([Customer Data Platform](customer-data-platform.md)).

To get a card that isn't there, ask a developer ([Ready-made tiles](ready-made-tiles.md), [Writing a data source](writing-a-data-source.md)).
{: .developer }

## Add a text

Say what a dashboard is for, or how to read a figure, on the dashboard itself.

1. In edit mode, [add a tile](#add-a-tile): choose **Text** under **Widgets**. The new tile says **Configure this tile**.
2. Open its **Properties**, fill in the fields and select **Apply**.
3. Select **Save**.

| Field | What it is |
|---|---|
| **Title** | This is the tile's heading. It is required and starts as "Text". |
| **Description** | You can add text of up to 200 characters, which shows under the title. |
| **Text** | This is what the tile shows. It is required and holds up to 10,000 characters. |

- **Plain text.** Line breaks are kept. There are no links or formatting, and HTML shows as typed.
- **Long texts.** A text longer than its tile scrolls. In [print and PDF](dashboards.md#print-a-dashboard) the tile grows to show all of it, and an [email](email-reports.md#what-the-email-shows) holds the whole text.
- **Range and filters.** The text is the same whatever you choose, so the tile says nothing about filters that aren't applied.
- **No data actions.** There's no **Show as table**, **Export CSV** or **Show records**.
- **Who reads it.** Everyone who can see the dashboard, or the view the tile is on, can read it, and so can a subscriber's email. Don't write anything that some of those readers may not see.
- **AIRA.** The [AIRA analyst](aira-agent.md) doesn't read the text.

## Set a tile's properties

The properties panel opens on the right when you select **Properties** on a tile's bar. The dashboard stays visible beside it. The panel is titled with the tile's title, for example "New contacts properties", has a close cross (x) at the top, and ends with **Apply**. There's no **Cancel** button.

![The properties panel of a New contacts by country tile, with title, description, date, view, group by, measure and top N](assets/images/building-a-dashboard/properties-panel.png)

For a data source tile the panel asks, in this order:

1. **Title**: This is the tile's heading, and it is required.
2. **Description**: You can add text of up to 200 characters, which shows under the title. Use it for what the title can't say, such as who counts as an active contact. The tile shows up to two lines; hover over the text to read the rest.
3. **Date**: Choose the date the dashboard's range filters on, or **None (all dates)** ([Views › Pick the date](views.md#pick-the-date)). It appears only when the data source gives you a choice.
4. **View**: Choose how the tile shows the data. Only the views this data source supports are offered; [**Map**](views.md#map) appears for data sources that have countries.
5. The fields of the chosen view come next, such as **Measure**, **Group by**, **Split by** or **Grain**. Fields the view doesn't use are hidden. [Views](views.md) lists each view's fields.
6. If the data source has settings of its own, they follow under a heading with the data source's name.
7. **Filter configuration**: If the tile reads any [dashboard filter](#keep-a-tile-out-of-a-filter-or-fix-its-values), you choose here what the tile does with each one.

For a custom widget the panel asks for the **Title** and **Description**, then the widget's own properties, and then **Filter configuration** if the widget has filters; there's no **View**. A [text tile](#add-a-text) is a widget with one property, **Text**.

Select **Apply**. If everything is valid, the panel closes, a message says "Applied. Others see the change once you save the dashboard.", the tile reloads with its new properties, and the keyboard focus returns to the tile's **Properties** button. The close cross and Escape close the panel without changing the tile. If you changed a field first, the panel asks "You have unsaved changes"; choose **Discard** to close it anyway, or **Cancel** to go back to the panel.

## Set the data source's own settings

Some data sources have settings of their own, chosen per tile. **Form submissions**, for example, lets you count one form instead of all. The settings are drawn with the administration's usual controls: drop-downs, selectors, check boxes, number boxes. A field can appear only when another one has a value: in the example site's **Orders** data source, **Minimum grand total** appears only while **Only large orders** is checked.

![The Forms list of a Form submissions tile with the site's forms](assets/images/building-a-dashboard/data-source-settings.png)

What each setting means is up to the data source. Its label and tooltip are the best guide; ask the developer who wrote it for anything they don't explain.

### Validation messages

Fields are checked as you fill them in. A field that fails shows a message in red below it, and **Apply** stays unavailable until every field is valid. The server checks all of them again when you select **Apply**; if it finds a problem, the panel stays open and nothing is saved. For example:

- "Choose a form." shows under the **Form** field of the example site's **Form leads** tile when you leave it empty.
- "Enter the smallest grand total to count." shows under an empty **Minimum grand total** of an **Orders** tile.
- "Enter a grand total of 1 or more." shows under a **Minimum grand total** of 0.

![The message Enter the smallest grand total to count under an empty Minimum grand total field](assets/images/building-a-dashboard/validation-messages.png)

The wording comes from the developer of the data source, so it names what to fix. Required fields are marked with an asterisk (*).

A tile that was valid can become invalid later, for example when a developer adds a rule or removes a field the tile used. It then shows **Configure this tile** instead of its data; open its properties, fill in what is missing, and apply ([Tile messages › Configure this tile](tile-messages.md#configure-this-tile)).

## Keep a tile out of a filter or fix its values

A tile normally follows the dashboard's [filters](reading-a-dashboard.md#filter-the-whole-dashboard). **Filter configuration**, at the end of its properties, changes that. It has a section for each filter the tile reads. The heading of a section says what is set, so you can read them all while they are closed; select it to open or close the section. One that changes something starts open.

![The Filter configuration part of a tile's properties: Country open and always using Germany, State, Channel and Marketing team closed and following the dashboard](assets/images/building-a-dashboard/filter-configuration.png)

| Choice | What the tile does | In the list behind its [information icon](reading-a-dashboard.md#not-filtered-by) |
|---|---|---|
| **Follow the dashboard** (default) | The tile uses what people choose in the filter. | Nothing |
| **Ignore this filter** | The tile shows all data, whatever people choose. | **Not filtered by Country**, while the filter is in use |
| **Always use chosen values** | The tile uses the values you choose, whatever people choose. | **Always filtered by Country: Germany**, always |

For example:

- **A company total.** Add a second revenue tile, choose **Ignore this filter** under **Country**, and title it "Revenue, all countries". It stays as a total beside the tiles that follow the filter.
- **Germany against France.** Add two tiles with the same view. Under **Country**, choose **Always use chosen values** in both, with **Germany** in one and **France** in the other.

Then select **Apply**, and **Save** in the header. **Always use chosen values** needs at least one value: without one, **Apply** says "Choose at least one value of the filter “Country”, or another option for it."

- The list offers the values you may choose yourself. A value the tile already has stays when someone who isn't offered it applies the panel. One that no longer exists shows as its stored value, such as a code name, and "(no longer available)".
- A view that [locks the filter](dashboard-views.md#filters-in-a-view) also narrows a tile that ignores it. A tile with fixed values then shows only the values that are in both. If there are none, it says "None of this data is available to you."
- Fixed values apply also when the filter isn't on the [dashboard's list](dashboards.md#choose-the-filters).
- When every tile ignores a filter or has fixed values for it, the **Filters** panel doesn't offer it.
- A tile's settings can leave out a filter its data source has, such as **Form** on an **Activities** tile that doesn't count only form submissions. That filter isn't listed. If you set it before you changed the tile's settings, it is kept, without effect.
- None of this is a permission. Anyone with **Update** can change it, and people may see the other data elsewhere.

## Move and resize tiles with the mouse

The grid has 12 columns. Tiles snap to whole cells.

- **Move:** drag the tile by the grip (⋮) at the start of its purple bar. A dashed outline shows where it will land. Drop it there.
- **Resize:** drag any edge or corner of the tile. Dragging the top or left edge also moves the tile's top or left side. A dashed outline and a size readout such as "4 × 6" (columns × rows) show the new size.

![Top pages being dragged, with a dashed outline where it will land](assets/images/building-a-dashboard/move-with-mouse.png)

![Submissions by form being resized, with its new size shown](assets/images/building-a-dashboard/resize-with-mouse.png)

Rules while you move and resize:

- A tile can't go past the 12th column, and is at most 24 rows high.
- A tile can't be smaller than the minimum its developer set, 2 columns by 2 rows unless they chose otherwise.
- Dropping a tile onto other tiles pushes them down. Tiles never move up on their own to fill a gap; gaps stay where you leave them.

The new layout goes to your unsaved copy when you drop the tile or let go of the edge or corner. If you changed the dashboard in another browser tab since, your last move is dropped: the page shows the current layout and says "You changed this dashboard in another tab, so your last move was dropped. The current layout is shown now." Make your change again from there.

## Move and resize tiles with the keyboard

Every move and resize can be done without a mouse, under the same rules.

1. Press Tab until the focus is on the tile itself. The tile gets a focus outline and its bar appears.
2. Press the arrow keys to move the tile one cell at a time.
3. Press Shift and the arrow keys to resize it: Shift+→ makes it wider, Shift+↓ taller.
4. Press Escape to undo the keyboard change.

The change goes to your unsaved copy when the focus leaves the tile. The arrow keys move the tile only while the tile itself has the focus, so they still work normally in its buttons and tables.

A screen reader announces each change, for example "Moved Form submissions to column 5, row 3" or "Resized New contacts by country to 4 columns, 6 rows". A line above the grid reminds you of the keys: "To move a tile with the keyboard, focus the tile and press the ← ↑ → ↓ keys. Press Shift + arrow keys to resize it. Press Esc to undo the keyboard change."

## Remove a tile

1. In edit mode, point at the tile or focus it, and select **Remove** (bin) on its bar.
2. Confirm. The dialog says "Its settings are deleted when you save."

The tile leaves your unsaved copy at once, and the live dashboard when you save, for everyone. Only the tile is removed: the data source and its data stay, and you can add the tile again at any time. Its settings are deleted with it. Before you save, **Revert to published** brings the tile back.

## Save or cancel your changes

In edit mode **Save** is in the header row. Its drop-down has **New view** ([Views of a dashboard](dashboard-views.md#make-a-view)) and one of these two choices:

- **Revert to published** is offered when you have unsaved changes. It asks "Discard your changes?" and explains that the dashboard goes back to how it was last saved and that this can't be undone. Choose **Discard**, or **Keep them** to go on editing.
- **Cancel** is offered when you have no unsaved changes. It leaves edit mode at once.

What happens to your changes:

- **Save** publishes everything at once and leaves edit mode. A message says "Dashboard saved." From then on everyone sees the new dashboard, and emails, AIRA and the MCP server use it.
- **Revert to published** discards them and leaves edit mode. Who can see the dashboard and its saved views isn't among them; you change that on **General**, at once ([Views of a dashboard](dashboard-views.md#choose-who-can-see-it)).

### Leave without saving

You can leave the page, or close the browser, with unsaved changes. They are kept. When you open the dashboard again it shows the saved dashboard, with the bar "You have changes from December 21 that aren't saved. Only you can see them." (the date is that of your last change).

![The bar above the tiles that says there are unsaved changes, with Discard and Continue editing](assets/images/building-a-dashboard/unsaved-changes.png)

- **Continue editing** opens edit mode with your changes.
- **Discard** asks "Discard your changes?" as **Revert to published** does, then deletes them.

There is one unsaved copy for each person and dashboard. It isn't part of continuous integration, and it is deleted with the dashboard or the user.

### When someone else saved first

If somebody else saved the dashboard after you began changing it, **Save** asks "Someone else saved this dashboard". It explains that replacing their version loses their changes. Choose:

- **Go back** to stay in edit mode. To keep their changes and give up yours, then select **Revert to published** in the drop-down of **Save**.
- **Replace theirs** to save yours over theirs.

### Related pages

- [Views of a dashboard](dashboard-views.md)
- [Views](views.md)
- [Tile messages](tile-messages.md)
- [Walkthrough: form submissions](walkthrough-form-submissions.md)
