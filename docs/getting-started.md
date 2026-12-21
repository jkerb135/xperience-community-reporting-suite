---
title: Getting started
parent: Developers
nav_order: 10
---

# Getting started

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add the **Dashboards** application to the Xperience administration: install one package, register it with one line, and mark the assembly that holds your data sources. Marketers can then build dashboards from every data source you register.

## Requirements

| Requirement | Version |
|---|---|
| .NET | 10 (`net10.0`) |
| Xperience by Kentico (`Kentico.Xperience.Admin`) | 32.0.2 |

The library works with and without Kentico's Customer Data Platform; there's no setting for it ([Customer Data Platform in code](developer-customer-data-platform.md)).

## Install the package

Install the package into the project that hosts the Xperience administration. Nothing in it runs on the live site.

```powershell
dotnet add package XperienceCommunity.Reporting --prerelease
```

The package is a prerelease, so `dotnet add package` finds it only with `--prerelease`.

## Register the library

Call `AddXperienceReporting` once, in `Program.cs`, next to the other service registrations:

<!-- sample: GettingStarted.cs#add-reporting -->
```csharp
builder.Services.AddXperienceReporting();
```

The method is in the `Microsoft.Extensions.DependencyInjection` namespace, so it needs no extra `using`. Without this call the library does nothing: the application doesn't appear, and no table is created.

When the site starts, the library creates its five database tables (`XperienceReporting_Dashboard`, `XperienceReporting_Tile`, `XperienceReporting_View`, `XperienceReporting_Subscription` and `XperienceReporting_Draft`, which holds each editor's unsaved changes) if they don't exist, and the **Dashboards** application appears under **Digital marketing** for roles with its **View** permission ([Permissions](permissions.md)). The first time, it also creates a dashboard, **Marketing overview**, from the [data sources that come with the library](built-in-data-sources.md).

## Mark the assembly with your data sources

The library reads data source, widget and filter registrations only from assemblies marked with Kentico's `AssemblyDiscoverable` attribute, as Kentico does for its own registration attributes. Mark every project that holds registrations, the site's own project included, in its `.csproj`:

```xml
<ItemGroup>
  <AssemblyAttribute Include="CMS.AssemblyDiscoverableAttribute" />
</ItemGroup>
```

A registration in an unmarked assembly is ignored without an error: its data source simply isn't in the **Add tile** dialog.

## Options

The defaults suit most sites. To change them, pass a delegate:

<!-- sample: GettingStarted.cs#add-reporting-options -->
```csharp
builder.Services.AddXperienceReporting(options =>
{
    // How long one tile may load before it shows an error: 1 second to 5 minutes. Default: 30 seconds.
    options.TileTimeout = TimeSpan.FromSeconds(20);

    // The longest date range a dashboard can show, in days, both ends included: 1 to 3,650. Default: 366.
    options.MaxRangeDays = 731;
});
```

| Option | Default | Allowed | Effect |
|---|---|---|---|
| `TileTimeout` | 30 seconds | 1 second to 5 minutes | A tile still loading after this long stops and shows an error. Each tile has its own timeout. |
| `MaxRangeDays` | 366 | 1 to 3,650 | The longest range, both ends included, that a tile accepts. Longer ranges are refused before any query runs. |
| `MaxExportRows` | 50,000 | 1 to 500,000 | The most rows one [exported file](exporting.md) may hold. Data with more rows is refused, never cut. |
| `EmailReports` | false | true or false | Lets people get dashboards by email. Read [Setting up email reports](email-reports-setup.md) before you turn it on. |
| `CurrencyCode` | `USD` | Three letters, such as `EUR` | The currency of the amounts the **Orders** and **Products sold** data sources show, in tiles, exports and emails. One currency per site: nothing is converted, because Xperience stores amounts without a currency. A wrong value stops the host at startup. |
| `ReadyMadeTiles` | The library's 19 tiles | Any that can be added to a dashboard | The finished tiles of the **Add tile** dialog. See [Ready-made tiles](ready-made-tiles.md). |

## What is checked at startup

Problems stop the site at startup rather than on a marketer's first click:

- **Registrations** are read and checked when `AddXperienceReporting` runs: every identifier, display name, type, size, filter and data source description. One `InvalidOperationException` lists every problem at once. Calling `AddXperienceReporting` a second time throws too. [Troubleshooting](troubleshooting.md) explains each message.
- **Options**, the [ready-made tiles](ready-made-tiles.md) among them, are validated when the host starts. An option out of its range stops the host with an `OptionsValidationException`, for example: `DataAnnotation validation failed for 'ReportingOptions' members: 'MaxRangeDays' with the error: 'The field MaxRangeDays must be between 1 and 3650.'.`

Next, give marketers something to measure: [Writing a data source](writing-a-data-source.md), or [SQL data sources](sql-data-sources.md) for data in Kentico's database.

### Related pages

- [Writing a data source](writing-a-data-source.md)
- [Caching and limits](caching-and-limits.md)
- [Troubleshooting](troubleshooting.md)
- [Example site](example-site.md)
