---
title: Building a dashboard
parent: Marketers
nav_order: 30
---

# Building a dashboard

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add tiles to a dashboard, set what each one shows, and arrange them on the grid, the way you place widgets with Page Builder. You need the application's **Update** permission; without it the dashboard has no **Edit dashboard** button.

## Edit mode

1. Open the dashboard.
2. Select **Edit dashboard**. The dashboard switches to edit mode: **Edit dashboard** becomes **Done**, an **Add tile** button appears, and the free cells of the grid are drawn as dashed squares.
3. When you're finished, select **Done**.

There's nothing to save: every change is stored the moment you make it, and is what everyone sees from then on.

In edit mode a tile at rest looks as it does when reading the dashboard. Point at a tile, or move the keyboard focus into it, and a purple bar appears along its top edge, as on a Page Builder widget:

| Part of the bar | What it does |
|---|---|
| Drag grip (⋮) and title | Drag to move the tile |
| **Properties** (cogwheel) | Opens the tile's properties panel |
| **Export CSV** (down arrow) | Exports the tile's data ([Exporting](exporting.md)) |
| **Remove** (bin) | Removes the tile |

![Edit mode with the bar of the Submissions by form tile, white icons on purple](assets/images/building-a-dashboard/edit-mode.png)

The tile also gets an outline and a resize grip in its bottom-right corner; every edge and corner of the tile can be dragged to resize it.

### Tiles hidden from you

A tile shows only to people who have the permission of its data source, and **View** in every workspace its settings read, such as a form's workspace ([Permissions › Data source permissions](permissions.md#data-source-permissions)). In edit mode you may meet a tile you lack that for. It shows **Hidden from you** and "You don't have permission to see this data. The tile shows only to people who have it."

![A tile in edit mode that says Hidden from you](assets/images/tile-messages/hidden-from-you.png)

You can still move, resize and remove it, so that you don't break the layout of people who see it. Its bar has no **Properties** and no **Export CSV**, and it shows no data. Outside edit mode the tile is left out for you, as for everyone else without the permission ([Tile messages › Hidden from you](tile-messages.md#hidden-from-you)).

For people who don't see a tile, a row left empty closes up. An empty space beside a tile they do see stays. Put tiles meant for one audience in rows of their own, so nobody is left with gaps.

## Add a tile

1. In edit mode, select **Add tile**. The **Add tile** dialog opens.
2. Find what you want to show. Finished tiles come first:
   - **Audience**, **Website**, **Forms** and any headings your developers added: ready-made tiles. They show data as soon as you add them, and you can change them afterward like any other tile.
   - **Custom**: tiles your developers programmed for something special, such as a funnel. They have no view to choose.
   - **Build your own**: data you can show in any view that fits it. Choose one when no finished tile shows what you need.

   Type in **Search** to narrow the cards by name, description and heading.
3. Select a card, then **Add tile**.

![The Add tile dialog with ready-made tiles under Audience, Website and Forms](assets/images/building-a-dashboard/add-tile-dialog.png)

The tile is added at the first free spot of the grid that fits it, scanning from the top row down and each row from left to right, gaps between tiles included. It gets the size chosen for it (4 columns by 3 rows unless a developer chose otherwise), and its title is the card's name. A tile from **Build your own** shows **Configure this tile** until you set its properties.

To choose the place yourself, point at free space on the grid in edit mode. A dashed **Add tile** box marks the space; click it and pick a card as above. The tile goes there, in its usual size or as large as the space allows. If the space is smaller than the tile's minimum size, the tile goes to the first free spot instead. Tiles already on the dashboard don't move.

The dialog lists only what you may use: a tile whose permission your role doesn't have isn't offered, and neither is one that doesn't work with your site's marketing setup ([Customer Data Platform](customer-data-platform.md)).

To get a card that isn't there, ask a developer ([Ready-made tiles](ready-made-tiles.md), [Writing a data source](writing-a-data-source.md)).
{: .developer }

## Set a tile's properties

The properties panel opens on the right when you select **Properties** on a tile's bar. The dashboard stays visible beside it. The panel is titled with the tile's title, for example "New contacts properties", has a close cross (x) at the top, and ends with **Apply**. There's no **Cancel** button.

![The properties panel of a New contacts tile, open beside the dashboard, with title, description, view and measure](assets/images/building-a-dashboard/properties-panel.png)

For a data source tile the panel asks, in this order:

1. **Title**: the tile's heading. Required.
2. **Description**: optional text under the title, up to 200 characters. Use it for what the title can't say, such as who counts as an active contact. The tile shows up to two lines; hover over the text to read the rest.
3. **View**: how the tile shows the data. Only the views this data source supports are offered.
4. The fields of the chosen view, such as **Measure**, **Group by** or **Grain**. Fields the view doesn't use are hidden. [Views](views.md) lists each view's fields.
5. The data source's own settings, under a heading with the data source's name, if it has any.

For a custom widget the panel asks for the **Title** and **Description** and then the widget's own properties; there's no **View**.

Select **Apply**. If everything is valid, the panel closes, the tile reloads with its new properties, and the keyboard focus returns to the tile's **Properties** button. The close cross and Escape close the panel without changing the tile. If you changed a field first, the panel asks "You have unsaved changes"; choose **Discard** to close it anyway, or **Cancel** to go back to the panel.

## Set the data source's own settings

Some data sources have settings of their own, chosen per tile. **Form submissions**, for example, lets you count one form instead of all. The settings are drawn with the administration's usual controls: drop-downs, selectors, check boxes, number boxes. A field can appear only when another one has a value: in the example site's **Orders** data source, **Minimum grand total** appears only while **Only large orders** is checked.

![The Forms list of a Form submissions tile with the site's forms](assets/images/building-a-dashboard/data-source-settings.png)

What each setting means is up to the data source. Its label and tooltip are the best guide; ask the developer who wrote it for anything they don't explain.

### Validation messages

Fields are checked as you fill them in. A field that fails shows a message in red below it, and **Apply** stays unavailable until every field is valid. The server checks all of them again when you select **Apply**; if it finds a problem, the panel stays open and nothing is saved. For example:

- "Choose a form." under the **Form** of the example site's **Form leads** tile left empty;
- "Enter the smallest grand total to count." under an empty **Minimum grand total** of an **Orders** tile;
- "Enter a grand total of 1 or more." under a **Minimum grand total** of 0.

![The message Enter the smallest grand total to count under an empty Minimum grand total field](assets/images/building-a-dashboard/validation-messages.png)

The wording comes from the developer of the data source, so it names what to fix. Required fields are marked with an asterisk (*).

A tile that was valid can become invalid later, for example when a developer adds a rule or removes a field the tile used. It then shows **Configure this tile** instead of its data; open its properties, fill in what is missing, and apply ([Tile messages › Configure this tile](tile-messages.md#configure-this-tile)).

## Move and resize tiles with the mouse

The grid has 12 columns. Tiles snap to whole cells.

- **Move:** drag the tile by its purple bar. A dashed outline shows where it will land. Drop it there.
- **Resize:** drag any edge or corner of the tile. Dragging the top or left edge also moves the tile's top or left side. A dashed outline and a size readout such as "4 × 6" (columns × rows) show the new size.

![Top pages being dragged, with a dashed outline where it will land](assets/images/building-a-dashboard/move-with-mouse.png)

![Submissions by form being resized, with its new size shown](assets/images/building-a-dashboard/resize-with-mouse.png)

Rules while you move and resize:

- A tile can't go past the 12th column, and is at most 24 rows high.
- A tile can't be smaller than the minimum its developer set, 2 columns by 2 rows unless they chose otherwise.
- Dropping a tile onto other tiles pushes them down. Tiles never move up on their own to fill a gap; gaps stay where you leave them.

The new layout is saved when you drop the tile or let go of the edge or corner. If someone else, or you in another browser tab, moved, added or removed a tile since you opened the dashboard, your change isn't saved: the page shows the current layout and a message says so. Make your change again from there.

## Move and resize tiles with the keyboard

Every move and resize can be done without a mouse, under the same rules.

1. Press Tab until the focus is on the tile itself. The tile gets a focus outline and its bar appears.
2. Press the arrow keys to move the tile one cell at a time.
3. Press Shift and the arrow keys to resize it: Shift+→ makes it wider, Shift+↓ taller.
4. Press Escape to undo the keyboard change.

The change is saved when the focus leaves the tile. The arrow keys move the tile only while the tile itself has the focus, so they still work normally in its buttons and tables.

A screen reader announces each change, for example "Moved Form submissions to column 5, row 3" or "Resized New contacts by country to 4 columns, 6 rows". A line above the grid reminds you of the keys: "To move a tile with the keyboard, focus the tile and press the ← ↑ → ↓ keys. Press Shift + arrow keys to resize it. Press Esc to undo the keyboard change."

## Remove a tile

1. In edit mode, point at the tile or focus it, and select **Remove** (bin) on its bar.
2. Confirm.

The tile is removed for everyone. Only the tile is removed: the data source and its data stay, and you can add the tile again at any time. Its settings are deleted with it.

### Related pages

- [Views](views.md)
- [Tile messages](tile-messages.md)
- [Walkthrough: form submissions](walkthrough-form-submissions.md)
