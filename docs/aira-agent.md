---
title: Asking AIRA about dashboards
parent: Developers
nav_order: 78
---

# Asking AIRA about dashboards

> **Not released yet:** The package `XperienceCommunity.Reporting.Aira` isn't on nuget.org, so the install step below doesn't work yet.

> **Experimental:** This package is built on internal parts of Xperience that Kentico doesn't document or support for other developers, and that can change with any update. Test every Xperience update before you use it on a site people rely on. When something breaks, remove the package: your dashboards don't depend on it.

The package `XperienceCommunity.Reporting.Aira` adds a dashboard analyst to [AIRA](https://docs.kentico.com/documentation/business-users/aira), the assistant in the Xperience administration. People ask about the numbers on their dashboards in the AIRA chat, and can have a new dashboard made.

![The AIRA chat next to a dashboard, with an answer that compares two weeks of new contacts](assets/images/aira-agent/answer.png)

## Before you install it

- **Data goes to Kentico's AI service.** Numbers and labels the analyst reads leave your site ([What is sent](#what-is-sent)). Kentico describes how AIRA treats data in [Privacy and data protection](https://docs.kentico.com/documentation/developers-and-admins/configuration/aira-configuration#privacy-and-data-protection).
- **It uses your AIRA credits.** One question often takes several requests, because the analyst looks up the dashboards first and then reads each tile. The **Overview** and **Usage** tabs of the **AIRA** application show the credits.
- **Answers can be wrong.** The numbers come from your tiles, but the AI writes the text around them. Check a number on the dashboard before you act on it.

## Set it up

1. Make sure AIRA works on the site: its chat opens in the administration and answers.

2. Install the package next to `XperienceCommunity.Reporting`, in the same version:

   ```powershell
   dotnet add package XperienceCommunity.Reporting.Aira --prerelease
   ```

3. Add the analyst after `AddXperienceReporting`. The compiler reports `XCRAIRA001` until you confirm that you know it's experimental:

<!-- sample: AiraAgent.cs#add-aira -->
```csharp
#pragma warning disable XCRAIRA001 // The dashboard analyst relies on Kentico internals that can change with any update.
services.AddXperienceReportingAira();
#pragma warning restore XCRAIRA001
```

   In `Program.cs`, `services` is `builder.Services`.

4. Restart the site, open AIRA and ask "What dashboards do I have?"

To turn it off, remove the call. There's no switch for it in the **AIRA** application.

### Xperience versions

| Package | Tested with Xperience |
|---|---|
| 0.x (preview) | 32.0.2 up to, not including, 32.1.0 |

NuGet refuses to install the package with another version. If another version runs anyway, the analyst isn't added, the site and AIRA work as usual, and the log has the warning `AIRA_VERSION_NOT_TESTED`.

## Choose which data it may read

The analyst reads a tile only when the developer of its data source or widget allowed it:

<!-- sample: SqlDataSources.cs#orders-registration -->
```csharp
[assembly: RegisterReportDataSource<OrdersSource>(
    "DancingGoat.Orders",
    "Orders",
    Description = "This data source reports the count, revenue and customers of the Dancing Goat store's orders.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15,
    AllowAssistant = true)]
```

`AllowAssistant` is false unless you set it. Set it when every dimension holds values that may leave the site, such as countries, products or statuses. Leave it out when a dimension can hold a name, an email address, or text that visitors typed: a chart grouped by it would send those values.

The agent also can't use an optional data source that a developer hasn't switched on, such as **Orders** without `IncludeDigitalCommerce` ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)).

| Data source that comes with the library | Readable | Why |
|---|---|---|
| **Contacts** | Yes | It holds only counts by day and country. |
| **Form submissions** | Yes, except **Rows** | It holds only counts by day and form. |
| **Products sold** | Yes | It holds units and sales by day, product, SKU, status and country. |
| **Members** | Yes | It counts new members by day, status and how they sign in, without names or email addresses. |
| **Emails** | Yes | It holds results by day, email, purpose and channel, and no recipients. |
| **Activities** | No | Its page addresses can hold anything that a site puts in them. |
| **Orders** | No | It holds customers' names and email addresses. |
| **Content items** | No | It holds the names of items, also unpublished ones, and of the people who changed them. |

These can't be changed. To make activities readable, register a data source of your own without the page address.

## What is sent

| | Sent to the AI service |
|---|---|
| Names of the dashboards and tiles the user can open, and of their data sources | Yes. The names are sent even for tiles that the analyst may not read. |
| Names and descriptions of data sources, widgets, fields and measures | Yes, when somebody asks for a new dashboard |
| Numbers and group names of tiles with `AllowAssistant` | Yes, for the tiles and days the question needs: at most 200 values per tile, text cut to 200 characters |
| Numbers of other tiles | Never |
| Tiles with the **Rows** view, which list single records | Never |
| Texts of [**Text** tiles](building-a-dashboard.md#add-a-text), and tables and texts of custom widgets | Never |
| Names of the filter values a view or a tile sets, such as a country or a form | Yes, with the numbers they narrow |
| What people type in the chat | Yes, as with any AIRA question |

## Who can see and do what

The analyst has the permissions of the person who asks, checked again on every call:

- It lists and reads the saved dashboards, never an editor's unsaved changes, and only dashboards and tiles this person can see: it lists the tiles of the view the person starts on, by the same rules as the page ([Views of a dashboard](dashboard-views.md)). It copies a tile the person can see, also from a restricted dashboard. It refuses one whose data the person couldn't see on their own: "It can't be copied, because the user doesn't have permission to see its data outside this dashboard." A dashboard the agent creates is for [the person who asked and administrators](#create-a-dashboard). It says that a tile doesn't exist when the person may not see it.
- Creating a dashboard needs the **Create** permission of the **Dashboards** application.
- It can't change, move or delete anything that exists.

## Ask it something

- "How many new contacts did we get last week, compared with the week before?"
- "Which form got more submissions in November than in October?"
- "Which tiles on Marketing overview show form submissions?"
- "Create a dashboard Weekly leads with the New contacts by week tile and submissions by form as bars."

AIRA picks the agent that answers. If you get a general answer, mention the dashboard or the tile by name.

## Create a dashboard

The analyst first lists the tiles it plans. Nothing is created until you select **Allow**; **Dismiss** creates nothing.

![The AIRA chat with the planned tiles of a new dashboard and the buttons Allow and Dismiss](assets/images/aira-agent/approve.png)

- Read the list above the buttons. The box with the buttons doesn't repeat it.
- **Allow in this conversation**, in the menu next to **Allow**, creates further dashboards in the same conversation without asking again.
- A copied tile keeps its settings, such as its form, including those [extenders](extending-data-sources.md#add-settings) added, and its ignored filters and fixed values. A new tile gets the default settings.
- The new dashboard is [only for you](dashboard-views.md#who-can-see-this) and administrators. If an administrator asked, it is for administrators only. Share it on its **General** page.
- It starts without filters, though selecting a chart item filters the other tiles. Add filters in edit mode with **Manage filters** ([Dashboards › Choose the filters](dashboards.md#choose-the-filters)).
- The dashboard is shared, unless tiles were copied from a workspace's dashboard; then it belongs to that workspace.
- The log records each one as `AIRA_DASHBOARD_CREATED`, with the IDs of the dashboard and the user.

Open the new dashboard and check it: change or remove tiles as on any other ([Building a dashboard](building-a-dashboard.md)).

## Limits

- It can't choose filters. It reads a tile as the view you see it on opens: a view's [locked values and the values it opens with](dashboard-views.md#filters-in-a-view) apply, the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with) apply where the view leaves the filter open, and so do a tile's [ignored filters and fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) and your [limits](filters.md#limit-what-a-person-may-see). The answer says which values narrow the numbers. Other filters are at **All**.
- It lists at most 50 dashboards, and creates at most 12 tiles.
- Text in your data, such as a form's name, is passed to the AI, which is told not to follow instructions in it. That isn't a guarantee, which is why creating needs your approval and nothing can be changed or deleted.
- The links it gives always use `/admin`.

## When it doesn't answer

| What you see | Cause |
|---|---|
| AIRA answers in general terms, or says it can't see dashboards | The analyst isn't added. Look in the log for `AIRA_VERSION_NOT_TESTED` or `AIRA_AGENT_FAILED`. If there's neither, mention a dashboard by name. |
| It says a tile isn't available to it | The data source has no `AllowAssistant`, or the tile lists single records. |
| It says a tile doesn't exist | The tile was deleted, or this person may not see its data. |
| A new dashboard is refused after **Allow** | The person lacks the **Create** permission. |
| A new dashboard is always rejected, without the buttons | Xperience changed how the chat asks for approval. Report it as an [issue](https://github.com/jkerb135/xperience-community-reporting-suite/issues). |

### Related pages

- [Writing a data source](writing-a-data-source.md)
- [Permissions](permissions.md)
- [Building dashboards with a coding agent](mcp-server.md)
- [Known limitations](known-limitations.md)
