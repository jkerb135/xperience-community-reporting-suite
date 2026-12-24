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

When the site starts, the library creates its five database tables (`XperienceReporting_Dashboard`, `XperienceReporting_Tile`, `XperienceReporting_View`, `XperienceReporting_Subscription` and `XperienceReporting_Draft`, which holds each editor's unsaved changes) if they don't exist, and the **Dashboards** application appears under **Digital marketing** for roles with its **View** permission ([Permissions](permissions.md)). It also creates the [system dashboards](provisioning-dashboards.md#system-dashboards) that are missing, among them **Marketing overview**, from the [data sources that come with the library](built-in-data-sources.md), unless you turn that off with [`CreateFirstDashboard`](#options). Only administrators see it until someone chooses roles and users on its **General** page ([Who can see this](dashboard-views.md#who-can-see-this)).

## Switch on the optional data sources

Four data sources are always there: **Contacts**, **Activities**, **Form submissions** and **Content items**. The other four belong to optional features of Xperience, so they are off until you call the matching method on the options. If the site has a store, sends marketing emails or lets people register, call the ones you need:

<!-- sample: GettingStarted.cs#add-reporting-include -->
```csharp
builder.Services.AddXperienceReporting(options => options
    .IncludeDigitalCommerce("USD")
    .IncludeEmailMarketing()
    .IncludeMembers());
```

| Method | Data sources | Ready-made tiles |
|---|---|---|
| none, always there | Contacts, Activities, Form submissions, Content items | 15 |
| `IncludeDigitalCommerce(currencyCode)` | Orders, Products sold | 9, under the heading **Store** |
| `IncludeEmailMarketing()` | Emails | 3, under **Email** |
| `IncludeMembers()` | Members | 2, under **Members** |

- The methods can be chained, and each returns the options. Without a call, a data source and its tiles aren't offered.
- `IncludeDigitalCommerce` needs the three-letter currency of the store, such as `USD` or `EUR`. Xperience stores amounts without a currency, so nothing is converted: **Orders** and **Products sold** show all amounts in this one currency, in tiles, exports and emails. A wrong code stops the site at startup with an `ArgumentException`: "A currency code is three letters, for example USD."
- Kentico's `UseCommerce()` doesn't switch it on. The library can't tell which features your site uses, so you say it here.
- Not included means that new tiles can't use the data source: it isn't in the **Add tile** dialog, neither as a ready-made tile nor under **Build your own**, and it isn't offered to the [AIRA agent](aira-agent.md) or the [MCP server](mcp-server.md). Tiles already on a dashboard keep working, and their properties can still be changed. Without `IncludeDigitalCommerce`, saved store tiles show amounts as plain numbers, without a currency.
- Your own data sources and tiles aren't affected, and a dashboard [created in code](provisioning-dashboards.md) may use any data source.

## Leave data sources and widgets out

To stop marketers from adding a data source or custom widget that your site shouldn't offer, call `Exclude` on the options with its identifier, or several. It works for those of the library, of a package and of your own, such as `options.Exclude("XperienceReporting.Activities", "XperienceReporting.Members")`.

- It isn't in the **Add tile** dialog any more, neither under **Build your own** nor through its ready-made tiles, and neither [AIRA](aira-agent.md) nor the [MCP server](mcp-server.md) can use it for new tiles.
- Tiles already on a dashboard keep working.
- Dashboards [created in code](provisioning-dashboards.md) may still use it, and so does **Marketing overview**, which uses **Contacts**, **Activities** and **Form submissions**. Set [`CreateFirstDashboard`](#options) to `false` so it isn't created. One that already exists keeps its tiles.
- An identifier that isn't a registered data source or widget stops the host at startup, with an `OptionsValidationException` ([Troubleshooting › Other startup errors](troubleshooting.md#other-startup-errors)). Identifiers are compared ignoring case.
- It wins over `IncludeDigitalCommerce`, `IncludeEmailMarketing` and `IncludeMembers`, in whichever order you call them. That way you can offer **Orders** without **Products sold**.

The identifiers of the library's data sources are under [Data sources that come with the library › Use them in code](built-in-data-sources.md#use-them-in-code).

## Mark the assembly with your data sources

The library reads data source, widget, filter and system dashboard registrations only from assemblies marked with Kentico's `AssemblyDiscoverable` attribute, as Kentico does for its own registration attributes. Mark every project that holds registrations, the site's own project included, in its `.csproj`:

```xml
<ItemGroup>
  <AssemblyAttribute Include="CMS.AssemblyDiscoverableAttribute" />
</ItemGroup>
```

A registration in an unmarked assembly is ignored without an error: its data source simply isn't in the **Add tile** dialog.

The display names you register can be [translated](translating.md#translate-the-names-you-register).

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
| `TileTimeout` | 30 seconds | 1 second to 5 minutes | A tile that is still loading after this long stops and shows an error. Each tile has its own timeout. |
| `MaxRangeDays` | 366 | 1 to 3,650 | A tile accepts a range of at most this many days, both ends included. Longer ranges are refused before any query runs. |
| `MaxExportRows` | 50,000 | 1 to 500,000 | One [exported file](exporting.md) may hold at most this many rows. Data with more rows is refused, never cut. |
| `EmailReports` | false | true or false | This option lets people get dashboards by email. Read [Setting up email reports](email-reports-setup.md) before you turn it on. |
| `CreateFirstDashboard` | true | true or false | This option decides whether the site has the **Marketing overview** [system dashboard](dashboards.md#the-first-dashboard), which is created at startup when it is missing and can't be deleted. Turning it off doesn't delete an existing one, but lets people delete it. |
| `ReadyMadeTiles` | The library's 29 tiles | Any that can be added to a dashboard | These are the finished tiles of the **Add tile** dialog. Those of a data source that isn't [included](#switch-on-the-optional-data-sources) are in the list but not offered. See [Ready-made tiles](ready-made-tiles.md). |
| `IncludeDigitalCommerce(currencyCode)`, `IncludeEmailMarketing()`, `IncludeMembers()` | Off | Methods, not properties | These methods switch on the optional data sources and their tiles ([above](#switch-on-the-optional-data-sources)). |
| `Exclude(componentIdentifiers)` | Nothing excluded | A method; identifiers of registered data sources and widgets | The method takes these data sources and widgets out of what new tiles can use ([above](#leave-data-sources-and-widgets-out)). |

## What is checked at startup

Problems stop the site at startup rather than on a marketer's first click:

- **Registrations** are read and checked when `AddXperienceReporting` runs: every identifier, display name, type, size, filter and data source description, and the code name and class of every system dashboard. One `InvalidOperationException` lists every problem at once. Calling `AddXperienceReporting` a second time throws too. [Troubleshooting](troubleshooting.md) explains each message.
- **System dashboard definitions** are checked when a missing dashboard is created. One that can't be stored is [logged](troubleshooting.md#all-log-events), and doesn't stop the site.
- **Options**, the [ready-made tiles](ready-made-tiles.md) among them, are validated when the host starts. An option out of its range stops the host with an `OptionsValidationException`, for example: `DataAnnotation validation failed for 'ReportingOptions' members: 'MaxRangeDays' with the error: 'The field MaxRangeDays must be between 1 and 3650.'.`

For everything else you can change, see [What you can change](what-you-can-change.md). Next, give marketers something to measure: [Writing a data source](writing-a-data-source.md), or [SQL data sources](sql-data-sources.md) for data in Kentico's database.

### Related pages

- [Writing a data source](writing-a-data-source.md)
- [Caching and limits](caching-and-limits.md)
- [Troubleshooting](troubleshooting.md)
- [Example site](example-site.md)
