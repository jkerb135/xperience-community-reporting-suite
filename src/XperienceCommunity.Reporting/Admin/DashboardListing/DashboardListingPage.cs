using System.Globalization;

using CMS.DataEngine;
using CMS.Membership;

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

/// <summary>Lists the dashboards; a row opens the dashboard, and editors create, rename and delete dashboards here.</summary>
/// <param name="tiles">Counts each dashboard's tiles.</param>
/// <param name="links">Builds the path of a row's settings page.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
[UIBreadcrumbs(false)]
internal sealed class DashboardListingPage(IInfoProvider<TileInfo> tiles, IPageLinkGenerator links) : ListingPage
{
    /// <summary>Tile counts by dashboard ID, read once per page of rows.</summary>
    private Dictionary<int, int>? tileCounts;

    /// <inheritdoc />
    protected override string ObjectType => DashboardInfo.OBJECT_TYPE;

    /// <inheritdoc />
    public override async Task ConfigurePage()
    {
        PageConfiguration.ColumnConfigurations
            .AddColumn(nameof(DashboardInfo.DashboardID), visible: false)
            .AddColumn(nameof(DashboardInfo.DashboardDisplayName), "Name", searchable: true, defaultSortDirection: SortTypeEnum.Asc, minWidth: 30)
            .AddColumn(nameof(DashboardInfo.DashboardGUID), "Tiles", sortable: false,
                formatter: (_, row) => TileCount((int)row[nameof(DashboardInfo.DashboardID)]).ToString(CultureInfo.CurrentCulture))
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

    /// <summary>Deletes a dashboard; Kentico deletes its tiles with it, as they are its child objects.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>The row action result that reloads the listing.</returns>
    [PageCommand(Permission = SystemPermissions.DELETE)]
    public override Task<ICommandResponse<RowActionResult>> Delete(int id) => base.Delete(id);

    /// <summary>Gives the number of tiles on a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <returns>The count; zero for a dashboard without tiles.</returns>
    private int TileCount(int dashboardId) =>
        (tileCounts ??= tiles.Get().Column(nameof(TileInfo.TileDashboardID)).GetEnumerableTypedResult()
            .GroupBy(tile => tile.TileDashboardID).ToDictionary(group => group.Key, group => group.Count())).GetValueOrDefault(dashboardId);
}
