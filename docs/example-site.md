---
title: Example site
parent: Developers
nav_order: 150
---

# Example site

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Try the Dashboards application on Kentico's Dancing Goat sample site, with and without Customer Data Platform. The repository's `examples/DancingGoat` is Dancing Goat (Xperience by Kentico 32.0.2) with the library added by project reference, and every code sample on these pages is a file of it.

## Requirements

- You need the .NET 10 SDK.
- You need a local SQL Server that accepts your Windows account.
- You need an Xperience by Kentico license key in a text file.

The example site switches on all three optional data sources (`IncludeDigitalCommerce`, `IncludeEmailMarketing` and `IncludeMembers`), so its **Add tile** dialog offers all 29 ready-made tiles ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)).

## Two databases

Customer Data Platform can't be turned off once a database has used it, so the example uses one database for each setup:

| Launch profile | Database | Customer Data Platform | Admin URL |
|---|---|---|---|
| `DancingGoat` | `xbyk_reporting` | Off | `http://localhost:36955/admin` |
| `DancingGoat (Customer Data Platform)` | `xbyk_reporting_cdp` | On | `http://localhost:36956/admin` |

The second profile sets `ReportingExample:CustomerDataPlatform` to `true` and points the connection string at the second database. Never run it against `xbyk_reporting`: that would turn Customer Data Platform on in the database for good.

## Create the databases

From the repository root:

```powershell
dotnet tool restore
```

```powershell
cd examples/DancingGoat
```

Create each database with Kentico's database manager, with an administrator password of your choice, the `CMSHashStringSalt` from `appsettings.json`, and your license file:

```powershell
dotnet kentico-xperience-dbmanager -- -s localhost -d xbyk_reporting -a "<admin password>" --hash-string-salt "<CMSHashStringSalt from appsettings.json>" --license-file "<path to license.txt>"
```

```powershell
dotnet kentico-xperience-dbmanager -- -s localhost -d xbyk_reporting_cdp -a "<admin password>" --hash-string-salt "<CMSHashStringSalt from appsettings.json>" --license-file "<path to license.txt>"
```

## Run it

```powershell
dotnet run --project examples/DancingGoat --launch-profile DancingGoat
```

```powershell
dotnet run --project examples/DancingGoat --launch-profile "DancingGoat (Customer Data Platform)"
```

Sign in at `/admin` as `administrator` with the password you chose, and open **Dashboards** under **Digital marketing**. The library creates its tables on the first start.

In Development the example has [email reports](email-reports.md) turned on. No email leaves the site: they all go to the **Virtual Inbox** application, about a minute after they're sent.

## The samples

The samples are in `examples/DancingGoat/Reporting/Docs/`, mostly one file per page. A page shows the code between a `// docs:start <name>` and a `// docs:end <name>` comment, and a test fails when a page and its file differ.

| File | Registers | Page |
|---|---|---|
| `GettingStarted.cs` | | [Getting started](getting-started.md) |
| `WritingADataSource.cs` | Data source **New customers** (`DancingGoat.NewCustomers`). It shows names and email addresses only as the records behind a number. | [Writing a data source](writing-a-data-source.md), [Detail rows](detail-rows.md#personal-data-only-as-records) |
| `ContentItems.cs` | Data source **Articles** (`DancingGoat.Articles`) | [Writing a data source › Read content items](writing-a-data-source.md#read-content-items) |
| `ExpiringContent.cs` | Data source **Expiring content** (`DancingGoat.ExpiringContent`). It needs a reusable field schema that the site doesn't have | [Writing a data source › Read several content types](writing-a-data-source.md#read-several-content-types) |
| `Analytics/WebsiteSessionsSource.cs` | Data source **Website sessions** (`DancingGoat.WebsiteSessions`) | [Writing a data source › Read an external API](writing-a-data-source.md#read-an-external-api) |
| `Analytics/WebsiteVisitorsSource.cs` | Data source **Website visitors** (`DancingGoat.WebsiteVisitors`) | [Writing a data source › Count unique visitors](writing-a-data-source.md#count-unique-visitors) |
| `Analytics/AnalyticsClient.cs`, `Analytics/FakeAnalyticsHandler.cs` | The analytics client both sources use, and the fake service behind it | [Writing a data source › Read an external API](writing-a-data-source.md#read-an-external-api) |
| `SqlDataSources.cs` | Data source **Orders** (`DancingGoat.Orders`); the form submissions data source, unregistered | [SQL data sources](sql-data-sources.md), [Detail rows](detail-rows.md) |
| `DataSourceExtenders.cs` | Extenders of the library's **Orders** (`DancingGoat.ReturningCustomers`) and **Contacts** (`DancingGoat.ContactDetails`) data sources. The first also adds the setting **New or returning customers** to Orders tiles. The second also adds the date **Last change** to Contacts, and leaves contacts with a `@dancinggoat.example` email address out of the library's Contacts tiles | [Extending a data source](extending-data-sources.md) |
| `OverdueOrders.cs` | Extender of the library's **Orders** data source (`DancingGoat.OverdueOrders`), which adds the setting **Older than (days)** | [Extending a data source › Overdue orders](extending-data-sources.md#narrow-by-age-overdue-orders) |
| `MarketingTeams.cs`, `MarketingTeamFilter.cs` | Filter **Marketing team** (`DancingGoat.MarketingTeam`), and extenders of the library's **Contacts** (`DancingGoat.ContactTeam`) and **Activities** (`DancingGoat.ActivityTeam`) data sources, which add it as a field, a filter and a record column | [Extending a data source › Marketing teams](extending-data-sources.md#group-and-filter-by-something-of-your-own-marketing-teams) |
| `DataSourceSettings.cs` | Settings of **Orders** | [Data source settings](data-source-settings.md) |
| `Filters.cs` | Filter **Payment method** (`DancingGoat.PaymentMethod`) | [Filters](filters.md) |
| `FilterLimits.cs` | Filter **Country** (`ReportingFilters.Country`), replacing the library's with one that limits the `GermanTeam` role to Germany. It limits nobody until a role with that code name exists and has members | [Filters › Limit what a person may see](filters.md#limit-what-a-person-may-see) |
| `CustomWidgets.cs` | Widget **Carts and orders** (`DancingGoat.CartsAndOrders`), with the orders as records; widget **Carts and orders by month** (`DancingGoat.CartsAndOrdersByMonth`), two measures side by side per month; widget **How revenue is counted** (`DancingGoat.RevenueNote`), a fixed text | [Custom widgets](custom-widgets.md) |
| `OrdersAndCustomers.cs` | Widget **Orders and new customers** (`DancingGoat.OrdersAndCustomers`) | [Custom widgets › Shape rows with ReportData](custom-widgets.md#shape-rows-with-reportdata) |
| `ReadyMadeTiles.cs` | Ready-made tile **Monthly revenue** (`DancingGoat.MonthlyRevenue`) | [Ready-made tiles](ready-made-tiles.md) |
| `CustomerDataPlatform.cs` | Widget **Active contacts** / **Active profiles** (`DancingGoat.ActivePeople`), with the contacts as records; data source **Custom activities** (`DancingGoat.CustomActivities`), without Customer Data Platform only | [Customer Data Platform in code](developer-customer-data-platform.md) |
| `ProvisioningDashboards.cs` | | [Provisioning dashboards](provisioning-dashboards.md) |
| `McpServer.cs` | | [Building dashboards with a coding agent](mcp-server.md) |
| `AiraAgent.cs` | | [Asking AIRA about dashboards](aira-agent.md) |
| `Testing.cs` | | [Testing](testing.md) |

The numbers of **Website sessions** and **Website visitors** are made up. `FakeAnalyticsHandler` answers the client's calls in the application, with no network and no account, and gives a day the same visits every time. These two sources need no [sample data](#sample-data).

The form submissions data source isn't registered, because the library's own [Form submissions](built-in-data-sources.md#form-submissions) data source does the same.

The example project must be marked `AssemblyDiscoverable` for these registrations to appear in the **Add tile** dialog ([Getting started › Mark the assembly with your data sources](getting-started.md#mark-the-assembly-with-your-data-sources)).

## Sample data

A new database has almost no visitor data, so most tiles show nothing. Fill it from **Sample data generator** under **Configuration** in the admin, in this order:

1. **Generate digital marketing sample data** (Kentico's card): it creates sample contacts with `@example.com` emails, plus page visits, form submission activities, email clicks and member registrations over the last 30 days.
2. **Generate reporting sample data** (this site's card, `examples/DancingGoat/Reporting/SampleData/`): it creates the data that the reporting examples read. The data is spread over the last 180 days, so the 7, 30 and 90 day ranges and their previous periods all have numbers. The card creates the following:
    - Every sample contact without a country gets one (USA, United Kingdom, Germany, Czech Republic, Canada or Australia), for the **Country** filter.
    - Every sample contact in the USA without a state gets one (Pennsylvania, Ohio, Virginia, New York, Texas or California), for the **State** and **Marketing team** filters.
    - 60% of the sample contacts get 1 to 3 **Coffee Samples** page visits, for the **Coffee sampler funnel**.
    - Each form gets up to 100 records, each with its form submission activity on the Dancing Goat website channel. About one submitter in five sends the same form 2 to 6 times (**Form leads** › **Only repeat submitters**). The Coffee sample list is sent only by Coffee Samples page visitors, after their first visit.
    - The card adds 70 store customers with 1 to 4 orders each (items, billing address, payment and shipping method, a status by age) and 50 empty carts, for **Orders**, **New customers**, **Carts and orders** and **Carts and orders by month**.
    - The card adds email statistics for the site's emails, recorded as Kentico records real sendings: each regular email sent once to 400 recipients, and every other email (autoresponders, confirmations, order status change) sent 0 to 3 times a day, with opens, clicks, bounces and, for regular emails, unsubscriptions, for [Emails](built-in-data-sources.md#emails). Kentico's statistics task also counts them for each email's **Statistics** page. This step is skipped when the site already has any email statistics, for example from real sendings, so sample records are never added to real ones.
    - The card adds 150 sample members with `@members.example.com` addresses, more of them registered in recent months; about 1 in 8 signed up with an outside account and about 1 in 20 are disabled, for [Members](built-in-data-sources.md#members). They have no password, so nobody can sign in as them.
    - The card creates five sample dashboards over that data, which are listed below.

The second card needs the first card's contacts. Running it again tops up the form records and the sample members and skips what it already made; it never deletes data. The sample members aren't store customers, and the customers have no member accounts, so **New customers** › **Has an account** shows only "No".

### Sample dashboards

The card creates these dashboards in **Dashboards** through `DashboardProvisioner` ([Provisioning dashboards](provisioning-dashboards.md)), each with a fixed code name starting `DancingGoat.Sample`. A dashboard whose code name already exists is skipped, so your changes to a sample dashboard survive running the card again; delete it to get the original back.

- **Marketing overview** (30 days) shows Coffee sample list submissions and unique submitters as numbers compared with the previous period, **Active contacts**, Contact Us submissions per day as a line and by country as a donut (top 5 and "Other"), the **Coffee sampler funnel**, and repeat submitters of the Coffee sample list by country as a table.
- **Store performance** (90 days) shows revenue, average order and order count compared with the previous period. It also shows revenue per week, orders per week split by status, orders by payment method as bars, revenue by shipping method as a donut, **New customers** per week split by **Has an account**, **Carts and orders**, and a table of orders, revenue and average order by status.
- **Form submissions detail** (90 days) shows the latest Contact Us submissions as detail rows. It shows Dancing Goat subscription submissions by country as bars and per month (submissions and contacts) as a line.
- **Emails and members** (90 days) shows open rate, click rate and new members as numbers compared with the previous period. It shows emails sent by purpose as bars and new members per week split by **Sign-in** (**Own account** or **Outside account**) as a line. **Email results** is a table of **Sent**, **Bounced**, **Open rate**, **Click rate** and **Unsubscribed** per email, sorted by **Sent**.
- **Tile states** (30 days) holds tiles that show no data, or hardly any. **Slow sample** runs into the tile timeout and shows an error with **Try again**. An Orders tile without a view asks to be configured. **Custom activities** has no data, because Dancing Goat logs no custom activity types (with Customer Data Platform on, it isn't available instead). Coffee sample list submitters with more than 6 submissions make an empty or nearly empty table.

The Form leads tiles count submissions on the Dancing Goat Pages website channel.

![The Emails and members dashboard over 90 days: open rate, click rate and new members compared with the previous period, emails sent by purpose as bars, new members per week by sign-in as lines, and the Email results table](assets/images/example-site/emails-and-members.png)

## Build dashboards with a coding agent

The example has the local MCP server set up, and `examples/DancingGoat/.mcp.json` points Claude Code at it. The server is off until you create a secret ([Building dashboards with a coding agent › Set it up](mcp-server.md#set-it-up), step 3; run it in `examples/DancingGoat`).

### Related pages

- [Getting started](getting-started.md)
- [Testing](testing.md)
- [Customer Data Platform in code](developer-customer-data-platform.md)
