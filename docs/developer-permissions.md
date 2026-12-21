---
title: Permissions in code
parent: Developers
nav_order: 80
---

# Permissions in code

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Decide which role sees which data: each data source and custom widget names one permission of the **Dashboards** application, and the library checks it on every tile load and in the **Add tile** dialog. Administrators grant the permissions in **Role management** ([Permissions](permissions.md)).

## Require a permission

Set `Permission` on the registration. The **Orders** data source requires the **Marketing data** permission:

<!-- sample: SqlDataSources.cs#orders-registration -->
```csharp
[assembly: RegisterReportDataSource<OrdersSource>(
    "DancingGoat.Orders",
    "Orders",
    Description = "Orders of the Dancing Goat store: count, revenue and customers.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15)]
```

| Value | Who can use the data source or widget |
|---|---|
| Not set | Roles with the application's **View** permission (`SystemPermissions.VIEW`), so everyone who can open a dashboard. |
| `ReportingPermissions.MarketingData` | Roles with **Marketing data**, the permission the data sources that come with the library require. Use it for data of the same sensitivity. |
| A permission of your own | Roles with that permission ([Custom permissions](#custom-permissions)). |

The permissions the application declares, as constants of `ReportingPermissions` and Kentico's `SystemPermissions`:

| Permission | Constant | Name in Role management |
|---|---|---|
| View, Create, Update, Delete | `SystemPermissions.VIEW`, `CREATE`, `UPDATE`, `DELETE` | View, Create, Update, Delete |
| Marketing data | `ReportingPermissions.MarketingData` (`"XperienceReporting.MarketingData"`) | Marketing data |
| View personal data | `ReportingPermissions.ViewPersonalData` | View personal data |
| Export personal data | `ReportingPermissions.ExportPersonalData` | Export personal data |

An empty `Permission` stops the site at startup with "the permission is empty" ([Troubleshooting](troubleshooting.md#startup-errors)). The name isn't checked against the declared permissions at startup: a misspelled name is a permission nobody has, so its tiles show "You don't have permission" to everyone. Use the constants.

## What is checked, and when

| Where | Check |
|---|---|
| **Add tile** dialog | Lists only data sources and widgets whose permission the user has, and which work with the site's marketing setup. Adding another one by sending its identifier is refused. |
| Every tile load | The permission is checked before the cache, so a cached result another user loaded is never returned to a user without the permission. |
| Rows and export | The personal data permissions, when the rows contain personal data ([Personal data](personal-data.md)). <!-- verify in WP-6b --> |

Users with the **Administrator** privilege level have every permission.

## Custom permissions

To protect a data source with a permission of its own, such as "Coffee sampler data", declare it on the Dashboards application with a page extender carrying Kentico's `UIPermission` attribute, register the extender with Kentico's `PageExtender` assembly attribute, then name the permission in the registration's `Permission`. The permission appears in **Role management** under the **Dashboards** application.

<!-- sample: ../Examples/SamplerPermission.cs#sampler-permission-registration -->
```csharp
// Kentico loads a page extender only when it is registered.
[assembly: PageExtender(typeof(SamplerPermission))]
```

<!-- sample: ../Examples/SamplerPermission.cs#sampler-permission -->
```csharp
/// <summary>Declares a permission of this site's own on the Dashboards application; the Coffee sampler funnel widget needs it.</summary>
[UIPermission(SamplerPermission.Name, "Coffee sampler data")]
public sealed class SamplerPermission : PageExtender<DashboardsApplication>
{
    /// <summary>The permission's name.</summary>
    public const string Name = "DancingGoat.SamplerData";
}
```

Without the `PageExtender` registration the permission doesn't appear in Role management, and a data source that requires it can't be granted to anyone but administrators. The Coffee sampler funnel widget of the example site requires this one.

### Related pages

- [Permissions](permissions.md)
- [Personal data](personal-data.md)
- [Caching and limits](caching-and-limits.md)
