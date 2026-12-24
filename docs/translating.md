---
title: Translating and changing texts
parent: Developers
nav_order: 95
---

# Translating and changing texts

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Change any English text of the dashboards, tiles and emails, or add another language, with resource files of your own. The library registers its texts with Kentico's localization, so you don't need to change the library.

## The keys

Every key starts with `xperiencecommunity.reporting.`. The keys and their English texts are in two files.

| File | Localization target | Holds | Placeholders |
|---|---|---|---|
| [ReportingResources.resx](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/src/XperienceCommunity.Reporting/Localization/ReportingResources.resx) | `LocalizationTarget.Server` | It holds the texts the server writes, including the library's names and its emails. | `{0}`, `{1}` |
| [ReportingClientResources.resx](https://github.com/jkerb135/xperience-community-reporting-suite/blob/main/src/XperienceCommunity.Reporting/Localization/ReportingClientResources.resx) | `LocalizationTarget.Client` | It holds the texts of the dashboard's React components. | `{{name}}` |

Register your file for the same target as the key you replace. A counted text in the client file has two keys, one ending `_one` and one ending `_other`. A language with more plural forms needs a key for each of them, or those counts show in English: Czech, for example, also has `_few`.

## Change an English text

Register a resource file of your own under `SystemContext.SYSTEM_CULTURE_NAME`, the default system culture (English). A key that the library also has replaces the library's text. The example site registers one class for English and German.

<!-- sample: ReportingTexts.cs#reporting-texts -->
```csharp
using CMS.Base;
using CMS.Localization;

using DancingGoat.Reporting.Docs;

// ReportingTexts.resx holds the English texts, ReportingTexts.de-DE.resx the German ones.
[assembly: RegisterLocalizationResource(typeof(ReportingTexts), LocalizationTarget.Server, SystemContext.SYSTEM_CULTURE_NAME)]
[assembly: RegisterLocalizationResource(typeof(ReportingTexts), LocalizationTarget.Server, "de-DE")]

namespace DancingGoat.Reporting.Docs;

/// <summary>Stands for the site's resource files with its own report names and its changes to the library's texts.</summary>
public sealed class ReportingTexts;
```

The `.resx` files are named after the class and are in the same folder. The assembly must be [discoverable](getting-started.md#mark-the-assembly-with-your-data-sources), as the web project is. Add the keys you want to change to the English file, here `ReportingTexts.resx`. This entry renames the **Orders** data source:

```xml
<data name="xperiencecommunity.reporting.sources.orders.displayname" xml:space="preserve">
  <value>Store orders</value>
</data>
```

To change a text of the client file, register a second class in the same way with `LocalizationTarget.Client`.

## Add a language

1. Offer the language to users. Kentico's `AdminLocalizationOptions.SupportedCultures` sets the languages they can choose for the administration ([Admin UI localization](https://docs.kentico.com/documentation/developers-and-admins/customization/admin-ui-localization)).
2. Register a resource file under its culture code, such as `de-DE`, as the sample above does ([Register localization resources](https://docs.kentico.com/documentation/developers-and-admins/customization/admin-ui-localization/register-localization-resources)). The code must match the user's culture exactly.
3. Add the keys you translate to the `.de-DE.resx` file. For the client texts, register another class with `LocalizationTarget.Client`.

The example site's `ReportingTexts.de-DE.resx` translates a few texts, such as these:

```xml
<data name="xperiencecommunity.reporting.filters.country.displayname" xml:space="preserve">
  <value>Land</value>
</data>
<data name="xperiencecommunity.reporting.sources.orders.displayname" xml:space="preserve">
  <value>Bestellungen</value>
</data>
```

- A key you don't translate shows in English.
- Keep the placeholders of each text. A server translation with wrong placeholders shows the English text instead.
- Translate `xperiencecommunity.reporting.email.language` too, for example to `de`. It is the language the email's HTML declares.
- Dates, numbers and the chart axis on a dashboard follow the admin culture the user chose.
- Results are cached per language.

Scheduled emails use the server's language, not the subscriber's. **Send me one now** runs in your own request to the administration, so it uses your language.

## Translate the names you register

A name you register can be a localization expression, such as `{$dancinggoat.reports.newcustomers$}`. The key is in your own resource file for `LocalizationTarget.Server`.

- You can use an expression for the display name, `CustomerDataPlatformDisplayName` and `Description` of a data source or widget.
- You can use one for the display name of a filter.
- You can use one for the names of fields and measures that `Describe` declares, and of the columns that `GetRowColumns` returns.
- You can use one for the `Title`, `CustomerDataPlatformTitle`, `Group` and `Description` of a [ready-made tile](ready-made-tiles.md).

<!-- sample: TranslatedNames.cs#translated-names -->
```csharp
/// <summary>Names the count with a key of the site's resource file, which the library reads in the reader's language.</summary>
/// <param name="source">Collects the fields.</param>
public override void Describe(RowReportDataSourceBuilder<CustomerInfo> source) => source
    .TimeDimension("Created", "Created", customer => customer.CustomerCreatedWhen)
    .Count("Customers", "{$dancinggoat.reports.newcustomers$}");
```

The library describes data sources while the site starts, before Kentico's services exist. In `Describe`, write the expression. Don't call `ILocalizationService` or `ResHelper` there.

## What isn't translated

- Exceptions, startup checks and log entries aren't translated.
- What the MCP server and the AIRA analyst tell an AI model isn't translated, and neither are the names of the AIRA tools.
- The name of the scheduled task isn't translated.
- Data, such as country, status and channel names, isn't translated. It shows as stored.
- Stored names aren't translated again for each reader. A tile's title and description, and the name of the first dashboard, are saved in the language of whoever adds them (the first dashboard: the server's). They don't change with the reader. [**Reset to original**](dashboards.md#reset-a-dashboard-to-the-original) on **Marketing overview** saves them in the language of the person who resets. When that changes a tile's title, views that showed the tile lose it.
- Dashboards you [create in code](provisioning-dashboards.md) aren't translated. Their names and titles are stored as you write them, so don't use expressions there.

### Related pages

- [What you can change](what-you-can-change.md)
- [Writing a data source](writing-a-data-source.md)
- [Filters](filters.md)
- [Known limitations](known-limitations.md)
