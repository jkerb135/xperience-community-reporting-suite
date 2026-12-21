using System.Globalization;

using CMS.DataEngine;
using CMS.Membership;
using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Data;

[assembly: UIPage(
    parentType: typeof(DashboardsApplication),
    slug: "list",
    uiPageType: typeof(DashboardListingPage),
    name: "Dashboards",
    templateName: TemplateNames.LISTING,
    order: UIPageOrder.First)]

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>Lists the dashboards the user can open; a row opens the dashboard, and editors create, rename and delete dashboards here.</summary>
/// <param name="access">Reads the dashboards the user can open.</param>
/// <param name="workspaces">Names the dashboards' workspaces.</param>
/// <param name="links">Builds the path of a row's settings page.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
[UIBreadcrumbs(false)]
internal sealed class DashboardListingPage(DashboardAccess access, IInfoProvider<WorkspaceInfo> workspaces, IPageLinkGenerator links) : ListingPage
{
    /// <summary>The number of tiles of each dashboard the user can open, by the dashboard's ID.</summary>
    private Dictionary<int, int> tileCounts = [];

    /// <inheritdoc />
    protected override string ObjectType => DashboardInfo.OBJECT_TYPE;

    /// <inheritdoc />
    public override async Task ConfigurePage()
    {
        tileCounts = (await access.List(CancellationToken.None)).ToDictionary(item => item.Dashboard.Id, item => item.TileCount);
        PageConfiguration.QueryModifiers.AddModifier(query => query.WhereIn(nameof(DashboardInfo.DashboardID), tileCounts.Keys));
        PageConfiguration.ColumnConfigurations
            .AddColumn(nameof(DashboardInfo.DashboardID), visible: false)
            .AddColumn(nameof(DashboardInfo.DashboardDisplayName), "Name", searchable: true, defaultSortDirection: SortTypeEnum.Asc, minWidth: 30)
            .AddColumn(nameof(DashboardInfo.DashboardGUID), "Tiles", sortable: false,
                formatter: (_, row) => tileCounts.GetValueOrDefault((int)row[nameof(DashboardInfo.DashboardID)]).ToString(CultureInfo.CurrentCulture))
            .AddColumn(nameof(DashboardInfo.DashboardWorkspaceID), "Workspace", sortable: false, formatter: (value, _) => WorkspaceName(value as int? ?? 0))
            .AddColumn(nameof(DashboardInfo.DashboardDefaultRangeDays), "Default range", formatter: (value, _) => $"{value} days")
            .AddColumn(nameof(DashboardInfo.DashboardLastModified), "Last modified");

        PageConfiguration.HeaderActions.AddLink<DashboardCreatePage>("New dashboard", Icons.Plus);
        PageConfiguration.AddEditRowAction<DashboardSectionPage>();
        // The settings page sits under the dashboard's ID in the URL, which a link built once for the table can't carry, so the row action is a command that navigates.
        PageConfiguration.TableActions.AddCommand("Edit", nameof(Edit), Icons.Edit);
        PageConfiguration.TableActions.AddDeleteAction(nameof(Delete), "Delete", title: "Delete");
        await base.ConfigurePage();
    }

    /// <summary>Opens a dashboard's settings page.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>A response that navigates to the settings page.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public Task<INavigateResponse> Edit(int id) =>
        Task.FromResult(NavigateTo(links.GetPath<DashboardEditPage>(new PageParameterValues { { typeof(DashboardSectionPage), id } })));

    /// <summary>Deletes a dashboard the user can open; Kentico deletes its tiles with it, as they are its child objects.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>The row action result that reloads the listing.</returns>
    [PageCommand(Permission = SystemPermissions.DELETE)]
    public override async Task<ICommandResponse<RowActionResult>> Delete(int id) =>
        // No object has the ID 0, so a dashboard the user can't open gets the answer of a missing one.
        await base.Delete(await access.Find(id, CancellationToken.None) is null ? 0 : id);

    /// <summary>Names the workspace of a dashboard.</summary>
    /// <param name="workspaceId">The workspace's ID; 0 for a shared dashboard.</param>
    /// <returns>The name.</returns>
    private string WorkspaceName(int workspaceId) => workspaceId == 0 ? "Shared" : workspaces.Get(workspaceId)?.WorkspaceDisplayName ?? "(deleted)";
}
