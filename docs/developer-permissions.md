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
    Description = "This data source reports the count, revenue and customers of the Dancing Goat store's orders.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15,
    AllowAssistant = true)]
```

| Value | Who can use the data source or widget |
|---|---|
| Not set | Roles with the application's **View** permission (`SystemPermissions.VIEW`) can use it, so everyone who can open a dashboard can. |
| `ReportingPermissions.MarketingData` | Roles with **Marketing data** can use it. The data sources that come with the library require this permission, so use it for data of the same sensitivity. |
| A permission of your own | Roles with that permission can use it ([Custom permissions](#custom-permissions)). |

The permissions the application declares, as constants of `ReportingPermissions` and Kentico's `SystemPermissions`:

| Permission | Constant | Name in Role management |
|---|---|---|
| View, Create, Update, Delete | `SystemPermissions.VIEW`, `CREATE`, `UPDATE`, `DELETE` | View, Create, Update, Delete |
| Marketing data | `ReportingPermissions.MarketingData` (`"XperienceReporting.MarketingData"`) | Marketing data |
| Export | `ReportingPermissions.Export` (`"XperienceReporting.Export"`) | Export |
| Manage subscriptions | `ReportingPermissions.ManageSubscriptions` (`"XperienceReporting.ManageSubscriptions"`) | Manage subscriptions |
| Manage test traffic | `ReportingPermissions.ManageTestTraffic` (`"XperienceReporting.ManageTestTraffic"`) | Manage test traffic |

An empty `Permission` stops the site at startup with "the permission is empty" ([Troubleshooting](troubleshooting.md#startup-errors)). The name isn't checked against the declared permissions at startup: a misspelled name is a permission nobody has, so its tiles are hidden from everyone but administrators. Use the constants.

## Single records

`Permission` and seeing the dashboard aren't enough to see single records: the rows of a Rows tile, its export, and the records behind a figure. Put `[RecordsPermission]` on the data source or widget class to say who may, such as `[RecordsPermission(MembersApplication.IDENTIFIER)]`. A data source with a Rows view must have it, or the site doesn't start. Without it, nobody can list the records behind a figure, not even administrators ([Detail rows › Offer the records behind a number](detail-rows.md#offer-the-records-behind-a-number)).

## Limit which values a person sees

A permission shows a tile or hides it. To show the same tile to two people with different data, such as one team's country, override a filter's `GetAllowedValues` ([Filters › Limit what a person may see](filters.md#limit-what-a-person-may-see)). A limit reaches only tiles that apply that filter, so keep sensitive data behind a permission unless its data source applies it.

## What is checked, and when

A permission you declare always applies when someone views a tile, except **Marketing data**: whoever can see a dashboard or view sees its saved tiles without it ([Views of a dashboard › What seeing a dashboard opens](dashboard-views.md#what-seeing-a-dashboard-opens)). **Marketing data** and the workspaces below are needed to add a tile, to change its data and to put it on another view.

| Where | Check |
|---|---|
| **Add tile** dialog | The dialog lists only data sources and widgets whose permission the user has, and which work with the site's marketing setup. Adding another one by sending its identifier is refused. |
| Opening a dashboard | A tile whose permission (not **Marketing data**) the user lacks isn't sent at all. A tile whose data source or widget is no longer registered is sent, because its permission is unknown. |
| Every tile load | The permission is checked before the cache, so a cached result another user loaded is never returned to a user without the permission. |
| Saving a dashboard | The author can view every workspace a new or changed tile reads from ([Workspaces](#workspaces)), and has **Marketing data** for the library's data sources. |
| Export | The library checks the **Export** permission, then everything a tile load checks, and for a Rows tile the checks for single records. The query always runs again; the cache is neither read nor written. |
| Single records (Rows tile, its export, **Show records**) | The library checks every `[RecordsPermission]` of the class, and **View** in every workspace and channel named. With [`InWorkspace` or `InChannel`](detail-rows.md#filter-records-by-workspace-or-channel), a person needs **View** in at least one of those declared and gets only its records. These checks run on every request. A Rows tile's result is cached for each set of visible workspaces and channels; **Show records** and exports use no cache. |

Users with the **Administrator** privilege level have every permission.

## Workspaces

Kentico scopes some data to [workspaces](https://docs.kentico.com/documentation/developers-and-admins/configuration/users/role-management/workspaces), and a role can have access to the forms of one workspace and not of another. `Permission` covers the whole site, so a data source or widget that reads such data also overrides `GetWorkspaces` and names the workspaces for the tile's settings:

<!-- sample: SqlDataSources.cs#form-entries-workspaces -->
```csharp
/// <summary>Names the chosen form's workspace, so only users who can view its forms get data. Reads the database.</summary>
/// <param name="settings">The tile's settings.</param>
/// <param name="cancellationToken">Not used: the form is read synchronously.</param>
/// <returns>The form's workspace; none when no form is chosen or the form was deleted.</returns>
public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(FormEntriesSettings settings, CancellationToken cancellationToken) =>
    Task.FromResult(FindForm(settings).GetWorkspaces());
```

Each `ReportWorkspace` holds the application that owns the data and the workspace's ID. A user needs that application's **View** permission in every workspace named to add the tile, to change its settings and to offer the choices, such as the forms in the drop-down. Viewing a saved tile's figures doesn't need it: whoever can see the dashboard or view sees the tile. Its [single records](#single-records) do. If someone lacks the access when saving, the save is refused: "You can only add or change tiles whose data you can see yourself." If `GetWorkspaces` fails, the tile shows an error.

### Channels

Pages, emails and headless items belong to a channel and to no workspace. A data source or widget that reads them returns `new ReportChannel(channelId)` from `GetWorkspaces`, with the channel's `ChannelInfo.ChannelID`, one for each channel it reads. `ReportChannel` is a `ReportWorkspace`, so one list can hold both.

To add or change such a tile, a person needs the **View** permission of the channel's application, and for a website channel also the **Read** permission for all of its pages (or the channel's **Manage permissions** permission). A channel that no longer exists is refused. Administrators always pass. As with workspaces, viewing a saved tile's figures doesn't need this access; its single records do. The library's **Content items** data source names the channels of the items it counts this way.

The sample uses two helpers: one names a form's workspace, the other keeps forms the user can't view out of the drop-down.

<!-- sample: FormWorkspaces.cs#form-workspaces -->
```csharp
/// <summary>Keeps the forms of a workspace to the users who can view its forms.</summary>
public static class FormWorkspaces
{
    /// <summary>Names the workspace a tile about a form reads from.</summary>
    /// <param name="form">The chosen form, or null when none is chosen or it was deleted.</param>
    /// <returns>The form's workspace in the Forms application; none without a form.</returns>
    public static IReadOnlyList<ReportWorkspace> GetWorkspaces(this BizFormInfo? form) =>
        form is null ? [] : [new ReportWorkspace(typeof(FormsApplication), form.FormWorkspaceID)];

    /// <summary>Lists the forms to offer in a Form drop-down, by display name. Reads the database.</summary>
    /// <param name="forms">Reads Form Builder forms.</param>
    /// <param name="users">Gives the signed-in user.</param>
    /// <param name="permissions">Evaluates that user's access to a workspace.</param>
    /// <returns>The forms the user can view; every form when nobody is signed in, as for the local MCP server.</returns>
    public static async Task<IEnumerable<BizFormInfo>> ListViewable(this IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users,
        IWorkspacePermissionEvaluator permissions)
    {
        var all = (await forms.Get().OrderBy(nameof(BizFormInfo.FormDisplayName)).GetEnumerableTypedResultAsync()).ToList();
        if (await users.Get() is null)
        {
            return all;
        }

        var viewable = new HashSet<int>();
        foreach (int workspaceId in all.Select(form => form.FormWorkspaceID).Distinct())
        {
            if ((await permissions.Evaluate(WorkspaceDataPermissions.VIEW, typeof(FormsApplication), workspaceId)).Succeeded)
            {
                viewable.Add(workspaceId);
            }
        }

        return all.Where(form => viewable.Contains(form.FormWorkspaceID));
    }
}
```

- Without the override, only `Permission` is checked for the figures, so everyone with it sees the data of every workspace.
- `GetWorkspaces` runs on every load, also when the result is cached. Keep it fast.
- It also runs before the settings are checked, so they can be empty or no longer valid. Return no workspaces for them, as the sample does.
- The library also hides the detail columns in the tile's properties from an editor who can't view the workspace.
- Data that Kentico doesn't scope to workspaces, such as orders and contacts, can't be protected this way.
- Editors get a warning about people who are missing `Permission` ([Permissions › See who can't view a dashboard's tiles](permissions.md#see-who-cant-view-a-dashboards-tiles)), and one about people who see totals of workspaces or channels they can't view. The second asks `GetWorkspaces` ([Permissions › See who sees totals](permissions.md#see-who-sees-totals-of-data-they-cant-view)).
- The [local MCP server](mcp-server.md) has no signed-in user, so it lists every form and checks tiles without this rule. It never returns a tile's data.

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
[UIPermission(Name, "Coffee sampler data")]
public sealed class SamplerPermission : PageExtender<DashboardsApplication>
{
    /// <summary>The permission's name.</summary>
    public const string Name = "DancingGoat.SamplerData";
}
```

Without the `PageExtender` registration the permission doesn't appear in Role management, and a data source that requires it can't be granted to anyone but administrators. The Coffee sampler funnel widget of the example site requires this one.

### Related pages

- [Permissions](permissions.md)
- [Filters](filters.md)
- [Detail rows](detail-rows.md)
- [Caching and limits](caching-and-limits.md)
