using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

[assembly: UIPage(
    parentType: typeof(DashboardSectionPage),
    slug: DashboardEditPage.Slug,
    uiPageType: typeof(DashboardEditPage),
    name: "{$xperiencecommunity.reporting.settings.name$}",
    templateName: TemplateNames.EDIT,
    order: 200,
    Icon = Icons.Cogwheel)]

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Edits a dashboard's name, default range, extra filters and hidden filters, and who can see it and each of its views.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves the dashboard.</param>
/// <param name="access">Tells which dashboards and workspaces the user can open.</param>
/// <param name="links">Builds the dashboard's path.</param>
/// <param name="tiles">Reads the dashboard's tiles, to check the extra and hidden filters.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="activeDashboard">Tells the form's selectors which filters can be added and hidden.</param>
/// <param name="registry">Names the filters the dashboard already has added or hides.</param>
/// <param name="accessFields">Builds and reads the fields that tell who can see the dashboard and its views.</param>
/// <param name="permissions">Evaluates the permission to choose who can see it.</param>
[UIEvaluatePermission(SystemPermissions.UPDATE)]
internal sealed class DashboardEditPage(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    IInfoProvider<DashboardInfo> dashboards,
    DashboardAccess access,
    IPageLinkGenerator links,
    ITileStore tiles,
    TileFilters tileFilters,
    ActiveDashboardContext activeDashboard,
    ReportRegistry registry,
    AccessFields accessFields,
    IUIPermissionEvaluator permissions) : DashboardSettingsPageBase(formItems, formData, dashboards, access, links, tiles, tileFilters, activeDashboard, registry, accessFields, permissions)
{
    /// <summary>The page's part of the URL.</summary>
    internal const string Slug = "general";

    /// <summary>Gets or sets the dashboard's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardSectionPage))]
    public int EditedDashboardId { get; set; }

    /// <inheritdoc />
    protected override int? DashboardId => EditedDashboardId;
}
