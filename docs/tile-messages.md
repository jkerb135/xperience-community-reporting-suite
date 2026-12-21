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
| [This report couldn't be loaded.](#this-report-couldnt-be-loaded) | Try again or shorten the range; then ask an administrator |
| [You don't have permission to see this report.](#you-dont-have-permission-to-see-this-report) | Ask for the data source's permission |
| [No data for this range](#no-data-for-this-range) | Try a longer range or other filters |
| [Configure this tile.](#configure-this-tile) | Open the tile's properties and fix them |
| [Not available with this site's marketing setup.](#not-available-with-this-sites-marketing-setup) | Remove the tile |
| [This data source or widget is no longer available.](#this-data-source-or-widget-is-no-longer-available) | Ask a developer, or remove the tile |
| [This tile doesn't exist.](#this-tile-doesnt-exist) | Reload the dashboard |
| [You don't have permission to view personal data](#you-dont-have-permission-to-view-personal-data) | Ask for the permission, or show totals instead |
| [The range or a filter value is refused](#the-range-or-a-filter-value-is-refused) | Choose another range or filter value |

## Loading

The tile is fetching its data. Tiles load side by side, so some finish before others. A tile still loading after 30 seconds, or the time a developer set, stops and shows [This report couldn't be loaded.](#this-report-couldnt-be-loaded)

## This report couldn't be loaded.

The data source failed, took too long, or returned more data than a tile can show. The message never says which, because the details could include data you may not see.

1. Try again: reload the tile or the dashboard. <!-- verify in WP-6b -->
2. If it fails again, choose a shorter range. A long range is the most common reason a tile takes too long.
3. If it still fails, tell an administrator the dashboard and the tile's title.

People who can't edit the dashboard also see this message for a tile that needs [configuring](#configure-this-tile). Ask someone with the application's **Update** permission to configure it.

The application log names the data source and the tile ID of every failed load, and why it failed.
[Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)
{: .developer }

## You don't have permission to see this report.

Each data source and custom widget can require a permission, and your role doesn't have the one this tile needs, or the tile reads from a workspace you can't view, such as another team's forms. Nothing was loaded for you; people with the permission see the tile's data. Ask an administrator for the permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)).

## No data for this range

The data source has nothing for the range and filters you chose: no form was submitted, no contact was created. Choose a longer range, or **All** in the filters. Some data sources and custom widgets show their own message instead, such as "No carts or orders in this range." <!-- verify in WP-6b -->

A [Number](views.md#number) tile shows 0 rather than this message.

## Configure this tile.

Only people who can edit the dashboard see this message. The tile's properties don't fit its data source any more, for example:

- a required setting was never filled in;
- a developer removed a field the tile's view used, or added a rule its settings don't meet.

1. Open the tile's **Properties** ([Building a dashboard › Set a tile's properties](building-a-dashboard.md#set-a-tiles-properties)). A message appears under every field that needs attention.
2. Fix the fields and select **Apply**.

## Not available with this site's marketing setup.

The data source or custom widget works only with, or only without, Customer Data Platform, and your site uses the other setup. Nothing was loaded. This usually happens to a dashboard moved from another environment. The tile won't load on this site; remove it ([Building a dashboard › Remove a tile](building-a-dashboard.md#remove-a-tile)). See [Customer Data Platform](customer-data-platform.md).

## This data source or widget is no longer available.

The data source or custom widget the tile was built from no longer exists on the site: a developer removed or renamed it, or the site's code is older than the dashboard. The tile keeps its place on the dashboard but can't load.

- People who can edit the dashboard also see the data source's identifier, for example `DancingGoat.EmailStatistics`. Give it to a developer if the data source should come back; otherwise remove the tile.
- Everyone else sees only the message.

## This tile doesn't exist.

Someone removed the tile, or the whole dashboard changed, after you opened it. Reload the dashboard.

## You don't have permission to view personal data

The tile shows detail rows ([Views › Rows](views.md#rows)) with personal data, such as names or email addresses, and your role doesn't have the **View personal data** permission. Nothing is loaded for you. <!-- verify in WP-6b -->

- Ask an administrator for the permission ([Permissions › Personal data](permissions.md#personal-data)), or
- if you can edit the dashboard, change the tile to a view of totals, such as a [Table](views.md#table).

## The range or a filter value is refused

The tile names the problem:

| Message | Cause |
|---|---|
| "The range starts after it ends." | The custom range's first day is after its last day. |
| "The range ends after today." | The range includes days in the future. |
| "The range is longer than 366 days." | The range is longer than the site allows; 366 days unless a developer changed it. |
| "The range starts too early to compare it with a previous period." | The range starts so early that the period before it can't exist. |
| "A filter value is not one of the filter's options." | The link or browser tab holds a filter value that no longer exists, for example a deleted payment method. |

Choose a preset range, or **All** in the filter. These usually come from an old link or a browser tab left open.

## This dashboard has no tiles yet

Not a tile message, but what an empty dashboard shows. People who can edit the dashboard can add tiles ([Building a dashboard › Add a tile](building-a-dashboard.md#add-a-tile)). <!-- verify in WP-6b -->

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
