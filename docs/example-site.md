---
title: Example site
parent: Developers
nav_order: 150
---

# Example site

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Try the Dashboards application on Kentico's Dancing Goat sample site, with and without Customer Data Platform. The repository's `examples/DancingGoat` is Dancing Goat (Xperience by Kentico 32.0.2) with the library added by project reference, and every code sample on these pages is a file of it.

## Requirements

- The .NET 10 SDK
- A local SQL Server that accepts your Windows account
- An Xperience by Kentico license key in a text file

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

## The samples

The samples are in `examples/DancingGoat/Reporting/Docs/`, one file per page. A page shows the code between a `// docs:start <name>` and a `// docs:end <name>` comment, and a test fails when a page and its file differ.

| File | Registers | Page |
|---|---|---|
| `GettingStarted.cs` | | [Getting started](getting-started.md) |
| `WritingADataSource.cs` | Data source **New customers** (`DancingGoat.NewCustomers`) | [Writing a data source](writing-a-data-source.md) |
| `SqlDataSources.cs` | Data source **Orders** (`DancingGoat.Orders`); the form submissions data source, unregistered | [SQL data sources](sql-data-sources.md), [Personal data](personal-data.md) |
| `DataSourceSettings.cs` | Settings of **Orders** | [Data source settings](data-source-settings.md) |
| `Filters.cs` | Filter **Payment method** (`DancingGoat.PaymentMethod`) | [Filters](filters.md) |
| `CustomWidgets.cs` | Widget **Carts and orders** (`DancingGoat.CartsAndOrders`) | [Custom widgets](custom-widgets.md) |
| `CustomerDataPlatform.cs` | Widget **Active contacts** / **Active profiles** (`DancingGoat.ActivePeople`); data source **Custom activities** (`DancingGoat.CustomActivities`), without Customer Data Platform only | [Customer Data Platform in code](developer-customer-data-platform.md) |
| `Testing.cs` | | [Testing](testing.md) |

The form submissions data source isn't registered, because the **Form submissions** data source planned for the library does the same.

The example project must be marked `AssemblyDiscoverable` for these registrations to appear in the **Add tile** dialog ([Getting started › Mark the assembly with your data sources](getting-started.md#mark-the-assembly-with-your-data-sources)). <!-- verify in WP-6b -->

## Sample data

A new database has almost no visitor data, so most tiles show nothing. Fill it from **Sample data generator** under **Configuration** in the admin, in this order:

1. **Generate digital marketing sample data** (Kentico's card): sample contacts with `@example.com` emails, plus page visits, form submission activities, email clicks and member registrations over the last 30 days.
2. **Generate reporting sample data** (this site's card, `examples/DancingGoat/Reporting/SampleData/`): what the reporting examples read, spread over the last 180 days so the 7, 30 and 90 day ranges and their previous periods all have numbers:
    - a country for every sample contact without one (USA, United Kingdom, Germany, Czech Republic, Canada or Australia), for the **Country** filter
    - 1 to 3 **Coffee Samples** page visits for 60% of the sample contacts, for the **Coffee sampler funnel**
    - up to 100 records in each form, each with its form submission activity on the Dancing Goat website channel; about one submitter in five sends the same form 2 to 6 times (**Form leads** › **Only repeat submitters**), and the Coffee sample list is sent only by Coffee Samples page visitors, after their first visit
    - 70 store customers with 1 to 4 orders each (items, billing address, payment and shipping method, a status by age) and 50 empty carts, for **Orders**, **New customers** and **Carts and orders**

The second card needs the first card's contacts. Running it again tops up the form records and skips what it already made; it never deletes data. The customers have no member accounts, so **New customers** › **Has an account** shows only "No".

### Related pages

- [Getting started](getting-started.md)
- [Testing](testing.md)
- [Customer Data Platform in code](developer-customer-data-platform.md)
