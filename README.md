# Xperience Community: Reporting

[![Community project](https://img.shields.io/badge/Community_project-grey?labelColor=orange)](#support) [![CI: Build and Test](https://github.com/jkerb135/xperience-community-reporting-suite/actions/workflows/ci.yml/badge.svg)](https://github.com/jkerb135/xperience-community-reporting-suite/actions/workflows/ci.yml)

> [!IMPORTANT]
> This is a **community project**. It is not built, maintained or supported by Kentico, and it is **not covered by Kentico's bug-fix policy** or any Kentico support agreement. See [Support](#support).

> [!WARNING]
> **Preview, not for production.** This package is in preview and should not be used on production sites. Public APIs, settings, database tables and administration screens may change in future releases, including in ways that break existing sites. Pin an exact package version and read the [release notes](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/CHANGELOG.md) before you upgrade.

## Description

This library adds report dashboards to the Xperience by Kentico administration. Developers define **data sources** in C#: what can be measured, what it can be grouped by, and who may see it. Marketers build **dashboards** from them in the **Dashboards** application.

- **Dashboards**: Each dashboard is a set of tiles on a 12-column grid. It is shared or kept to one workspace, and you arrange its tiles by drag and drop or with the keyboard.
- **Views**: A tile can show a number compared with the previous period, the same period last year or a target, lines by day, week or month, bars and columns (also split into side-by-side, stacked or 100% stacked parts), donuts, world maps, tables or detail rows. Custom widgets add funnels, and text tiles show plain text.
- **Ready-made tiles**: The library has 29 finished tiles about contacts, pages, referring sites, forms and content, and, when you switch them on, your store, your emails and your members. Four of them are on a **Marketing overview** dashboard that the library creates. You can add your own in code.
- **Ready-made data sources**: People build their own tiles from contacts, activities, form submissions and content items. A developer can also switch on orders, products sold, emails and members in code.
- **Data sources of your own**: You can declare fields and SQL expressions and let the library write the query, or answer the query in your own code.
- **Settings with Kentico's controls**: The administration's form components draw the settings of each tile, with their validation rules and visibility conditions.
- **Filters and date ranges**: The filters you register apply to the whole dashboard, and people choose a preset or custom date range.
- **Dashboards by email**: People subscribe to a dashboard and get its figures every day, week or month. The feature is off by default.
- **Permissions**: Whoever can see a dashboard sees the figures of its saved tiles, the same totals as everyone else. A new dashboard made in the admin is for its creator and administrators until someone shares it. Single records always need a permission of their own. A permission you declare on a data source or widget of your own is checked on every load. The data sources that come with the library need **Marketing data** only to add or change a tile, not to view it. See [Permissions](https://jkerb135.github.io/xperience-community-reporting-suite/permissions).
- **Customer Data Platform**: The library works on sites with and without it.
- **AIRA** (experimental, not released yet): A separate package lets you ask the AIRA chat about your dashboards. It relies on internal parts of Xperience. See [Asking AIRA about dashboards](https://jkerb135.github.io/xperience-community-reporting-suite/aira-agent).

## Overview

![A store performance dashboard over 90 days: revenue, average order and order count with their change from the previous period, orders by status as lines and shipping methods as a donut](https://raw.githubusercontent.com/jkerb135/xperience-community-reporting-suite/main/docs/assets/images/readme/dashboard.png)

In edit mode, **Add tile** opens a searchable list of cards. Pick one to put it on the dashboard, then save. See [Building a dashboard](https://jkerb135.github.io/xperience-community-reporting-suite/building-a-dashboard#add-a-tile).

![The Add tile dialog with a search box and tile cards grouped under Audience, Website, Forms and Store](https://raw.githubusercontent.com/jkerb135/xperience-community-reporting-suite/main/docs/assets/images/building-a-dashboard/add-tile-dialog.png)

The filters in use stay listed above the tiles, and a tile that can't use one of them says so. See [Reading a dashboard](https://jkerb135.github.io/xperience-community-reporting-suite/reading-a-dashboard#applied-filters).

![The Marketing overview dashboard filtered by country and channel, with the applied filters listed and tiles marked with the number of filters not applied](https://raw.githubusercontent.com/jkerb135/xperience-community-reporting-suite/main/docs/assets/images/reading-a-dashboard/applied-filters.png)

Point at a part of a chart to read its value. Where a data source offers records and you have permission, select the part to list them. See [Show the records behind a number](https://jkerb135.github.io/xperience-community-reporting-suite/reading-a-dashboard#show-the-records-behind-a-number).

![A column chart of each order status as a share of each month, with a tooltip giving the count and share of fulfilled orders in November](https://raw.githubusercontent.com/jkerb135/xperience-community-reporting-suite/main/docs/assets/images/views/column-stacked-100.png)

The list marks a **System** dashboard, one that comes with the site's code. It can't be deleted, and it can be reset to the original. See [Dashboards](https://jkerb135.github.io/xperience-community-reporting-suite/dashboards#reset-a-dashboard-to-the-original).

![The list of dashboards with a Type column that says System beside Marketing overview](https://raw.githubusercontent.com/jkerb135/xperience-community-reporting-suite/main/docs/assets/images/dashboards/dashboard-list.png)

## Requirements

### Library Version Matrix

| Xperience Version | Library Version |
| ----------------- | --------------- |
| >= 32.0.2         | 0.x (preview)   |

> [!NOTE]
> The first preview is tentatively planned for the first quarter (Q1) of 2027. The date may change.

The library is built and tested with Xperience 32.0.2. The library uses some of Kentico's internal APIs, which any Xperience update can change, so test an update before you deploy it. See [Known limitations](https://jkerb135.github.io/xperience-community-reporting-suite/known-limitations#xperience-versions).

### Dependencies

- [ASP.NET Core 10.0](https://dotnet.microsoft.com/en-us/download)
- [Xperience by Kentico](https://docs.kentico.com)

## Package Installation

Add the package to the project that hosts the Xperience administration, using the .NET CLI:

```powershell
dotnet add package XperienceCommunity.Reporting --prerelease
```

## Quick Start

1. Register the library in `Program.cs`:

   ```csharp
   builder.Services.AddXperienceReporting();
   ```

   If your site has a store, sends marketing emails or lets people register, switch on those data sources too, for example `options.IncludeDigitalCommerce("USD")`. See [Getting started](https://jkerb135.github.io/xperience-community-reporting-suite/getting-started#switch-on-the-optional-data-sources).

2. Mark the project that holds your data sources as discoverable, in its `.csproj`:

   ```xml
   <ItemGroup>
     <AssemblyAttribute Include="CMS.AssemblyDiscoverableAttribute" />
   </ItemGroup>
   ```

3. Register a data source and start the site. The **Dashboards** application appears under **Digital marketing**.

See [Getting started](https://jkerb135.github.io/xperience-community-reporting-suite/getting-started) and [Writing a data source](https://jkerb135.github.io/xperience-community-reporting-suite/writing-a-data-source).

## Full Instructions

View the [documentation site](https://jkerb135.github.io/xperience-community-reporting-suite/) for marketers, administrators and developers.

## Contributing

See [CONTRIBUTING.md](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/CONTRIBUTING.md) for how to propose a change, and [Contributing Setup](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/docs/Contributing-Setup.md) for building, testing and running the example site.

## License

Distributed under the MIT License. See [`LICENSE.md`](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/LICENSE.md) for more information.

## Support

This is a community project, maintained on a best-effort basis by its contributors. It is **not** an official Kentico product: Kentico's [support policy and bug-fix policy](https://github.com/Kentico/.github/blob/main/SUPPORT.md) do not apply, and Kentico support cannot help with it.

Report bugs and request features through [GitHub issues](https://github.com/jkerb135/xperience-community-reporting-suite/issues). There is no guaranteed response or fix time.

Report security issues privately through [GitHub security advisories](https://github.com/jkerb135/xperience-community-reporting-suite/security/advisories/new), not in a public issue. See [SECURITY.md](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/SECURITY.md).
