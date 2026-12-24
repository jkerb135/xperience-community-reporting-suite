using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

[assembly: UIPage(
    parentType: typeof(DashboardListingPage),
    slug: "create",
    uiPageType: typeof(DashboardCreatePage),
    name: "{$xperiencecommunity.reporting.listing.newdashboard$}",
    templateName: TemplateNames.EDIT,
    order: UIPageOrder.NoOrder)]

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Creates a dashboard, and chooses who can see it.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Saves the dashboard.</param>
/// <param name="access">Tells which dashboards and workspaces the user can open.</param>
/// <param name="links">Builds the new dashboard's path.</param>
/// <param name="tiles">Reads and saves what belongs to a dashboard.</param>
/// <param name="tileFilters">Tells which filters a tile reads; not used when creating.</param>
/// <param name="activeDashboard">Tells the form's selector which filters the dashboard can have; not used when creating.</param>
/// <param name="registry">The registered data sources and filters; not used when creating.</param>
/// <param name="accessFields">Builds and reads the fields that tell who can see the dashboard and its views.</param>
/// <param name="permissions">Evaluates the permission to choose who can see it, and those of data sources.</param>
/// <param name="customerDataPlatform">Tells which data sources work on this site.</param>
/// <param name="options">Tells which data sources are included on this site.</param>
[UIEvaluatePermission(SystemPermissions.CREATE)]
internal sealed class DashboardCreatePage(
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
    IUIPermissionEvaluator permissions,
    CustomerDataPlatformDetector customerDataPlatform,
    IOptions<ReportingOptions> options) : DashboardSettingsPageBase(formItems, formData, dashboards, access, links, tiles, tileFilters, activeDashboard, registry, accessFields, permissions,
        customerDataPlatform, options)
{
    /// <inheritdoc />
    protected override int? DashboardId => null;

    /// <summary>Saving needs Create; the base command asks for Update.</summary>
    /// <param name="args">The submitted form.</param>
    /// <returns>The save result.</returns>
    [PageCommand(Permission = SystemPermissions.CREATE)]
    public override Task<ICommandResponse> Submit(FormSubmissionCommandArguments args) => base.Submit(args);

    /// <summary>Form change round trips need Create, like saving.</summary>
    /// <param name="args">The changed form.</param>
    /// <returns>The form with its fields re-evaluated.</returns>
    [PageCommand(Permission = SystemPermissions.CREATE)]
    public override Task<ICommandResponse<FormChangeResult>> Change(FormChangeCommandArguments args) => base.Change(args);
}
