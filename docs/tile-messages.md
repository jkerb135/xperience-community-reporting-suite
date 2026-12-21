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
| [Loading](#loading) | Wait |
| [This tile couldn't load](#this-tile-couldnt-load) | Try again or shorten the range; then ask an administrator |
| [You don't have permission to see this data](#you-dont-have-permission-to-see-this-data) | Ask for the data source's permission |
| [No data for this range](#no-data-for-this-range) | Try a longer range or other filters |
| [Configure this tile](#configure-this-tile) | Open the tile's properties and fix them |
| [Not available with this site's marketing setup](#not-available-with-this-sites-marketing-setup) | Remove the tile |
| [This data source is no longer available](#this-data-source-is-no-longer-available) | Ask a developer, or remove the tile |

## Loading

The tile is fetching its data. Tiles load side by side, so some finish before others. A tile still loading after 30 seconds, or the time a developer set, stops and shows [This tile couldn't load](#this-tile-couldnt-load)

## This tile couldn't load

The data source failed, took too long, or returned more data than a tile can show. The message never says which, because the details could include data you may not see.

![A tile that couldn't load, with Try again](assets/images/tile-messages/could-not-load.png)

1. Select **Try again** on the tile.
2. If it fails again, choose a shorter range. A long range is the most common reason a tile takes too long.
3. If it still fails, tell an administrator the dashboard and the tile's title.

People who can't edit the dashboard also see this message for a tile that needs [configuring](#configure-this-tile). Ask someone with the application's **Update** permission to configure it.

The message also appears when the tile was removed after you opened the dashboard, and when an old link or browser tab asks for a range or a filter value that isn't allowed any more. Reload the dashboard, then choose a preset range and **All** in the filters.

The application log names the data source and the tile ID of every failed load, and why it failed.
[Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)
{: .developer }

## You don't have permission to see this data

![A tile that says you don't have permission, and to ask for access to Contacts](assets/images/tile-messages/no-permission.png)

Each data source and custom widget can require a permission, and your role doesn't have the one this tile needs, or the tile reads from a workspace you can't view, such as another team's forms. Nothing was loaded for you; people with the permission see the tile's data. Ask an administrator for the permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)).

## No data for this range

The data source has nothing for the range and filters you chose: no form was submitted, no contact was created. Choose a longer range, or **All** in the filters. Some data sources and custom widgets show their own message instead, such as "No carts or orders in this range."

![A tile with no data for the range](assets/images/tile-messages/no-data.png)

A [Number](views.md#number) tile shows 0 rather than this message.

## Configure this tile

Only people who can edit the dashboard see this message. The tile's properties don't fit its data source any more, for example:

- a required setting was never filled in;
- a developer removed a field the tile's view used, or added a rule its settings don't meet.

1. Open the tile's **Properties** ([Building a dashboard › Set a tile's properties](building-a-dashboard.md#set-a-tiles-properties)). **Configure** on the tile does the same. **Apply** is unavailable until every required field, marked with *, has a valid value.
2. Fill in the fields and select **Apply**.

![A tile that asks to be configured](assets/images/tile-messages/configure-this-tile.png)

## Not available with this site's marketing setup

![A tile that isn't available with this site's marketing setup](assets/images/tile-messages/not-available.png)

The data source or custom widget works only with, or only without, Customer Data Platform, and your site uses the other setup. Nothing was loaded. This usually happens to a dashboard moved from another environment. The tile won't load on this site; remove it ([Building a dashboard › Remove a tile](building-a-dashboard.md#remove-a-tile)). See [Customer Data Platform](customer-data-platform.md).

## This data source is no longer available

The data source or custom widget the tile was built from no longer exists on the site: a developer removed or renamed it, or the site's code is older than the dashboard. The tile keeps its place on the dashboard but can't load.

![A tile whose data source is gone, with its identifier and Remove tile](assets/images/tile-messages/no-longer-available.png)

- People who can edit the dashboard also see the data source's identifier, for example `DancingGoat.EmailStatistics`. Give it to a developer if the data source should come back; otherwise remove the tile.
- Everyone else sees only the message.

## This dashboard has no tiles yet

Not a tile message, but what an empty dashboard shows. People who can edit the dashboard can add tiles ([Building a dashboard › Add a tile](building-a-dashboard.md#add-a-tile)).

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
