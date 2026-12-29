---
title: Tile messages
parent: Marketers
nav_order: 70
---

# Tile messages

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

When a tile can't show data, it shows a message instead. Each message below says what happened and what you can do. One tile's problem never stops the rest of the dashboard: the other tiles load as usual.

| Message | What to do |
|---|---|
| [Loading](#loading) | Wait. |
| [This tile couldn't load](#this-tile-couldnt-load) | Try again or shorten the range. If it still fails, ask an administrator. |
| [Hidden from you](#hidden-from-you) | Ask for the data source's permission, or leave the tile. |
| [You can't see this tile's data](#you-cant-see-this-tiles-data) | Limit what the tile reads, or take the tile out. |
| [No data for this range](#no-data-for-this-range) | Try a longer range or other filters. |
| [Too many periods for a chart](#too-many-periods-for-a-chart) | Group by week or month, or shorten the range. |
| [Values below 0 have no share of a total](#values-below-0-have-no-share-of-a-total) | Choose **Stacked** or **Side by side**. |
| [None of this data is available to you](#none-of-this-data-is-available-to-you) | Ask a developer or an administrator, or leave the tile. |
| [Configure this tile](#configure-this-tile) | Open the tile's properties and fix them. |
| [This tile can't be shown](#configure-this-tile) | Ask someone who can edit the dashboard to fix it. |
| [Not available with this site's marketing setup](#not-available-with-this-sites-marketing-setup) | Remove the tile. |
| [This data source is no longer available](#this-data-source-is-no-longer-available) | Ask a developer, or remove the tile. |

## Loading

The tile is fetching its data. Tiles load side by side, so some finish before others. A tile still loading after 30 seconds, or the time a developer set, stops and shows [This tile couldn't load](#this-tile-couldnt-load).

## This tile couldn't load

The data source failed, took too long, or returned more data than a tile can show. The message never says which, because the details could include data you may not see.

![A tile that couldn't load, with Try again](assets/images/tile-messages/could-not-load.png)

1. Select **Try again** on the tile.
2. If it fails again, choose a shorter range. A long range is the most common reason a tile takes too long.
3. If it still fails, tell an administrator the dashboard and the tile's title.


An **Activities** tile also shows this message when the stored [test traffic rule](test-traffic.md#when-something-is-wrong) can't be read. Someone with **Manage test traffic** has to build the rule again and save it.

The message also appears when the tile was removed after you opened the dashboard, and when an old link or browser tab asks for a range or a filter value that isn't allowed any more. Reload the dashboard, then choose a preset range and **All** in the filters.

The application log names the data source and the tile ID of every failed load, and why it failed.
[Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)
{: .developer }

## Hidden from you

Readers never see this message: a tile they may not see is left out of their dashboard, with its title. Only people who can edit the dashboard meet it, and only in edit mode, so they know the tile exists and can move, resize or remove it.

![A tile in edit mode that says Hidden from you](assets/images/tile-messages/hidden-from-you.png)

A tile shows when the person has the permission a developer declared for its data source or custom widget. Without it, the tile says "You don't have permission to see this data. The tile shows only to people who have it." Nothing was loaded for you. You also meet it for your own unsaved tile whose data you can't see ([Views of a dashboard](dashboard-views.md#what-seeing-a-dashboard-opens)).

- You can move, resize and remove the tile. You can't open its **Properties**, export it or see its data.
- Outside edit mode it's left out for you too.
- For people who have the permission, the tile shows as usual.
- Ask an administrator for the permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)), or leave it if you shouldn't see that data.

When no tile is left for a reader, the dashboard says "There are no tiles for you on this dashboard" ([Reading a dashboard › Hidden tiles](reading-a-dashboard.md#hidden-tiles)).

## You can't see this tile's data

The tile has a lock and the title "You can't see this tile's data". You usually meet it while you edit a dashboard, for one of two reasons:

- You added the tile, or changed what it reads, but you don't have access to everything it reads. This happens with a **Content items** tile, which needs access to every workspace and channel it reads ([Data sources that come with the library › Who can add a Content items tile](built-in-data-sources.md#who-can-add-a-content-items-tile)).
- Someone removed the tile in the meantime.

The text for editors is "You don't have access to everything it reads, or it was removed. Limit what it reads in its properties, or take it out." The tile doesn't tell the two reasons apart. A reader of the dashboard who meets it sees "You don't have access to it, or it was removed."

![A tile in edit mode that says You can't see this tile's data](assets/images/tile-messages/no-access.png)

Open the tile's **Properties** and narrow **Kind** or **Content types** to what you can see, or remove the tile. **Save** is refused while such a tile is in your changes: "You can only add or change tiles whose data you can see yourself. Take these out, or undo your changes to them:" and the tiles' titles ([Views of a dashboard › What you can share](dashboard-views.md#what-you-can-share)).

## You don't have permission to see these records

A [Rows](views.md#rows) tile says this instead of showing rows. You can see the dashboard, but not the single records of this data source, or none of the workspaces or channels they belong to. The tile can't be exported. Ask an administrator for the permission ([Permissions › Who can show records](permissions.md#who-can-show-records)).

## No data for this range

The data source has nothing for the range and filters in use: no form was submitted, no contact was created. Choose a longer range, or **All** in the filters. A filter your [view locks](dashboard-views.md#filters-in-a-view) can't be changed; if its values no longer exist, ask an editor. Some data sources give their own advice under the message, because a longer range wouldn't help there ([Say what helps when there is no data](sql-data-sources.md#say-what-helps-when-there-is-no-data)). Some custom widgets show their own message instead, such as "No carts or orders in this range." A Rows tile that shows you only some workspaces' or channels' rows, and finds none, says "There are no records here that you have permission to view." instead; exporting it is refused with the same message.

A tile that doesn't follow the date range, such as one set to **None (all dates)** (the default for **Content items**), says "No data" instead: nothing matches its settings.

![A tile with no data for the range](assets/images/tile-messages/no-data.png)

A [Number](views.md#number) tile shows 0 rather than this message, unless its measure is an average: the average of nothing isn't 0, so it says "No data for this range".

## Too many periods for a chart

A [Bar or Column by date](views.md#bars-and-columns-by-date) holds at most 50 days, weeks or months. With more, the tile says for example "This range has 90 periods. A chart shows up to 50." and, under it, "Group by week or month in the tile's properties, or pick a shorter range." A [Line](views.md#line) shows more periods. Exporting the tile is refused with the first sentence.

## Values below 0 have no share of a total

A Bar or Column [stacked to 100%](views.md#split-bars-and-columns) draws each part as its share of the bar's total. A value below 0, such as a refund, has no share, so the tile says "Values below 0 have no share of a total." and, under it, "Choose Stacked or Side by side in the tile's properties." instead of a chart. Exporting the tile is refused with the first sentence.

## None of this data is available to you

Your site limits which data each person sees, for example to the countries of their team, and you may see none of what this tile filters by, or none of the values [your view](dashboard-views.md#filters-in-a-view) sets. It also shows when a tile's [fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) and the values your view locks have none in common. Nothing was loaded. If you should see it, ask an administrator or a developer. A tile that is limited to part of the data shows no message, so your figures can differ from a colleague's.

## Configure this tile

Only people who can edit the dashboard see this message. Everyone else sees "This tile can't be shown", and has to ask someone with the application's **Update** permission to fix it. The tile's properties don't fit its data source any more, for example:

- A required setting was never filled in, such as the text of a new [**Text** tile](building-a-dashboard.md#add-a-text).
- A developer removed a field the tile's view used, or added a rule its settings don't meet.
- A Line view has measures of different formats, such as a count and a percentage. **Apply** says "The measures of a Line view must have the same format. Put a count and a percentage, for example, on separate tiles." ([Views › Line](views.md#line)).
- The view stacks, also to 100%, a measure that can't be added up, such as an average or a unique count ([Views › Split bars and columns](views.md#split-bars-and-columns)).
- A developer removed the date the tile follows ([Views › Pick the date](views.md#pick-the-date)). The tile doesn't switch to another date.

1. Open the tile's **Properties** ([Building a dashboard › Set a tile's properties](building-a-dashboard.md#set-a-tiles-properties)). **Configure** on the tile does the same. **Apply** is unavailable until every required field, marked with *, has a valid value.
2. Fill in the fields and select **Apply**.

![A tile that asks to be configured](assets/images/tile-messages/configure-this-tile.png)

## Not available with this site's marketing setup

![A tile that isn't available with this site's marketing setup](assets/images/tile-messages/not-available.png)

The data source or custom widget works only with, or only without, Customer Data Platform, and your site uses the other setup. Nothing was loaded. This usually happens to a dashboard moved from another environment. The tile won't load on this site; remove it ([Building a dashboard › Remove a tile](building-a-dashboard.md#remove-a-tile)). See [Customer Data Platform](customer-data-platform.md).

## This data source is no longer available

The data source or custom widget the tile was built from no longer exists on the site: a developer removed or renamed it, or the site's code is older than the dashboard. The tile keeps its place on the dashboard but can't load.

![A tile whose data source is gone, with its identifier and Remove tile](assets/images/tile-messages/no-longer-available.png)

- People who can edit the dashboard also see the data source's identifier, for example `DancingGoat.EmailStatistics`. Give it to a developer if the data source should come back; otherwise remove the tile. Removing it, like any change in edit mode, takes effect for others when you save the dashboard.
- Everyone else sees only the message. The tile isn't hidden from anyone, because without the data source the library can't tell which permission it needs.

## Test traffic left out

This is a note, not a problem. A tile of the **Activities** data source says **Test traffic left out** under its ⓘ button while the site has a [test traffic rule](test-traffic.md): its numbers don't count the activities that the rule describes, also when the rule leaves nothing out of this tile. A printed dashboard shows the note under the tile. No tile can opt out. To change what is left out, someone with **Manage test traffic** opens **Test traffic**.

![A tile with its information button open, showing Test traffic left out](assets/images/test-traffic/tile-note.png)

## This dashboard has no tiles yet

This is not a tile message. It is what an empty dashboard shows. People who can edit the dashboard can add tiles ([Building a dashboard › Add a tile](building-a-dashboard.md#add-a-tile)).

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
