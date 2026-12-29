---
title: Deployment
parent: Administrators
nav_order: 20
---

# Deployment

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Build a dashboard once and move it to other environments with Kentico's own continuous integration and continuous deployment, the same way you move content types or forms.

## Move dashboards between environments

Dashboards and their tiles are objects that Xperience's continuous integration serializes, so they travel with the rest of your configuration:

| Object type | Holds |
|---|---|
| `xperiencereporting.dashboard` | Each object is one dashboard, with its code name, name, default range, filters and workspace. |
| `xperiencereporting.tile` | Each object is one tile, stored as a child of its dashboard, with its data source or widget, title, position, size, view, settings and filter rules. |
| `xperiencereporting.view` | Each object is one [view of a dashboard](dashboard-views.md), stored as a child of the dashboard, with its name, order, tiles, their arrangement and filter settings. It doesn't hold the roles and users that the view is for. |
| `xperiencereporting.trafficrule` | It holds the site's one [test traffic rule](test-traffic.md). Commit its folder too, so that every environment has the same rule. |

1. On the environment where the dashboard was built, with continuous integration turned on, the dashboard and its tiles are written to the repository folder (`App_Data/CIRepository` by default) as soon as they're saved with **Save**. Unsaved changes in edit mode aren't written, and the drafts that hold them aren't part of continuous integration. To write the whole database at once, run `dotnet run --no-build --kxp-ci-store` in the project folder.
2. Commit the files under `xperiencereporting.dashboard`, `xperiencereporting.tile` and `xperiencereporting.view` with the rest of your changes.
3. On the other environment, stop the site and run `dotnet run --kxp-ci-restore` in the project folder.

Views and their tiles are carried too; the roles and users who can see them are not, so choose them again on each environment ([Views of a dashboard](dashboard-views.md#who-can-see-this)). The choice **Only these roles and users** is carried, for the whole dashboard and for views. On the target site it arrives for administrators only, until someone with **Manage access** chooses people there, on the dashboard's **General** page.

A tile is a child of its dashboard: it's serialized, restored and deleted together with it. A restore also deletes the dashboards that aren't in the repository, as it does for every object type continuous integration covers. A [system dashboard](provisioning-dashboards.md#system-dashboards) deleted that way is created again at the next start. See Kentico's [Continuous Integration](https://docs.kentico.com/documentation/developers-and-admins/ci-cd/continuous-integration) for the details of store and restore, and [Configure CI/CD repositories](https://docs.kentico.com/documentation/developers-and-admins/ci-cd/configure-ci-cd-repositories) to include or exclude these object types.

### What to check after the move

- **The code must match.** A tile stores the identifier of its data source or widget, not the code. Deploy the site's code with the dashboards; a tile whose data source isn't on the target shows "This data source is no longer available" ([Tile messages](tile-messages.md#this-data-source-is-no-longer-available)).
- **The same marketing setup.** A data source made only for sites with, or without, Customer Data Platform shows "Not available with this site's marketing setup" on a site with the other setup.
- **Settings that point at objects by ID.** Some settings store the database ID of an object, such as a payment method chosen in a selector. IDs can differ between environments, so check such tiles on the target and set them again if they point at the wrong object. Settings that store code names, such as the form of a **Form submissions** tile, move safely.
- **Filter settings of views.** A [view's filter values](dashboard-views.md#filters-in-a-view) are moved as stored. The library's **Country**, **State**, **Channel** and **Form** filters store code names, so their values mean the same country, state, channel or form on the target. A filter of your own that stores IDs, or one whose values are read from data that differs on the target, can show the wrong data or no data there, so open each such view and choose again.
- **Dashboards stored before a dashboard had one list of filters.** Their files have no `DashboardFilters`. At its next start, the site gives each such dashboard the filters its tiles read, without those that were hidden and with those that were added, and turns off [Filter by any chart item](dashboards.md#filter-by-any-chart-item). The dashboard then offers the same filters as before. If the files still lack the list after that start, store the repository again.
- **Filter values of tiles.** A tile's [fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) are moved as stored too, so check them the same way.
- **The workspace must exist.** A dashboard that belongs to a workspace is stored with the workspace's name. On a site without that workspace the restore reports an error for the dashboard and its tiles, leaves them out and goes on with the rest; it never shares the dashboard instead. Create the workspace on the target, or include `cms.workspace` in the repository, together with `cms.contentfolder`, which Kentico requires for new workspaces.
- **Permissions.** Roles and their permissions are separate objects; grant the **Dashboards** permissions on the target as well ([Permissions](permissions.md)).
- **Email reports.** Subscriptions don't travel with continuous integration. A database copy does carry them, so leave the option `EmailReports` off everywhere but production ([Setting up email reports](email-reports-setup.md#turn-them-on)).

Developers can avoid ID-based settings by storing code names or GUIDs.
[Data source settings](data-source-settings.md)
{: .developer }

### Related pages

- [Permissions](permissions.md)
- [Tile messages](tile-messages.md)
- [Data source settings](data-source-settings.md)
