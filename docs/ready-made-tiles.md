---
title: Ready-made tiles
parent: Developers
nav_order: 72
---

# Ready-made tiles

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Offer finished tiles in the **Add tile** dialog, so marketers don't have to choose a view and settings for common reports. The library comes with [29 of them](built-in-data-sources.md#ready-made-tiles), 15 of them always, and 14 for the data sources a developer [switches on](getting-started.md#switch-on-the-optional-data-sources); this page shows how to add your own and remove any.

## Which one do I need?

| You want to | Write |
|---|---|
| Give marketers data they can count, group and draw in any view | A [data source](writing-a-data-source.md) |
| Offer a common report of a data source, with the view and settings already chosen | A ready-made tile |
| Show something that grouping and measures can't express, such as a funnel | A [custom widget](custom-widgets.md) |

A ready-made tile holds no code that reads data. It names a data source or custom widget and the choices a marketer would otherwise make.

## Add a ready-made tile

Add it to `ReadyMadeTiles` in the options:

<!-- sample: ReadyMadeTiles.cs#store-tiles -->
```csharp
/// <summary>Offers a tile with the revenue of each month in the Add tile dialog, under the heading Store.</summary>
/// <param name="options">The reporting options.</param>
public static void AddStoreTiles(this ReportingOptions options) =>
    options.ReadyMadeTiles.Add(new ReadyMadeTile("DancingGoat.MonthlyRevenue", "Store", "Monthly revenue", "DancingGoat.Orders")
    {
        Description = "This tile shows the total of all orders, by month.",
        View = ReportView.Line(["Revenue"], ReportGrain.Month),
        Width = 8,
        Height = 4,
    });
```

Call it where you register the library: `AddXperienceReporting(options => options.AddStoreTiles())`.

| Part | Required | Meaning |
|---|---|---|
| `Identifier` | Yes | It is a code name that no other ready-made tile has. |
| `Group` | Yes | It is the heading in the dialog. Tiles with the same group are listed together, in the order of the list. |
| `Title` | Yes | It is the name in the dialog and the title of the new tile. |
| `ComponentIdentifier` | Yes | It names the data source or custom widget. |
| `CustomerDataPlatformTitle` | No | It is the title while [Customer Data Platform](developer-customer-data-platform.md) is on. |
| `Description` | No | It is shown in the dialog and under the tile's title. |
| `IconName` | No | It is the icon in the dialog. By default, it is the data source's or widget's icon. |
| `View` | For a data source | It says how the tile shows its data. Write it as in [Provisioning dashboards](provisioning-dashboards.md). |
| `Properties` | No | It is an instance of the settings class of the data source, or of the properties class of the widget. |
| `ExtenderProperties` | No | These are the settings of the data source's [extenders](extending-data-sources.md#add-settings), with at most one instance of each of their settings classes. Extenders without one use their defaults. |
| `Width`, `Height` | No | These are the size in grid cells. By default, the tile has the default size of the data source or widget. |

`Group`, `Title`, `CustomerDataPlatformTitle` and `Description` can be [translated](translating.md#translate-the-names-you-register).

## Remove a ready-made tile

The list starts with all 29 of the library's tiles. To drop a whole feature, such as the store tiles, don't include its data source ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)): the tiles stay in the list, but aren't offered, and neither is any tile of your own built on that data source. To stop new tiles of a data source or widget altogether, **Build your own** included, use [`Exclude`](getting-started.md#leave-data-sources-and-widgets-out). To drop single tiles, remove them, or call `Clear` to start from an empty list:

<!-- sample: ReadyMadeTiles.cs#remove-tile -->
```csharp
options.ReadyMadeTiles.Remove(options.ReadyMadeTiles.Single(tile => tile.Identifier == "XperienceReporting.TopLandingPages"));
```

## Who is offered a tile

The rules are those of its data source or widget: a user without its permission isn't offered the tile, and neither is anyone on a site whose marketing setup it doesn't work with ([Permissions in code](developer-permissions.md)).

## What happens to tiles already added

A tile on a dashboard is a copy. Marketers can change everything about it, and changing or removing the ready-made tile later doesn't touch it.

## What is checked at startup

The site doesn't start when a ready-made tile can't be added to a dashboard. One `OptionsValidationException` lists every problem ([Troubleshooting › Ready-made tiles](troubleshooting.md#ready-made-tiles)).

### Related pages

- [Data sources that come with the library](built-in-data-sources.md)
- [Custom widgets](custom-widgets.md)
- [Provisioning dashboards](provisioning-dashboards.md)
- [Troubleshooting](troubleshooting.md)
