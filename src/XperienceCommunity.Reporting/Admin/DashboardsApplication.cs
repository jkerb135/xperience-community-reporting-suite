using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.DashboardListing;

[assembly: UIApplication(
    identifier: DashboardsApplication.IDENTIFIER,
    type: typeof(DashboardsApplication),
    slug: "dashboards",
    name: "{$xperiencecommunity.reporting.application.name$}",
    category: BaseApplicationCategories.DIGITAL_MARKETING,
    icon: Icons.Graph,
    templateName: TemplateNames.SECTION_LAYOUT)]

namespace XperienceCommunity.Reporting.Admin;

/// <summary>
/// The Dashboards application; declares the permissions every dashboard page and every tile evaluates. Extend it with a page extender
/// carrying <c>[UIPermission]</c> to declare a permission of your own data source or widget.
/// </summary>
[UIPermission(SystemPermissions.VIEW)]
[UIPermission(SystemPermissions.CREATE)]
[UIPermission(SystemPermissions.UPDATE)]
[UIPermission(SystemPermissions.DELETE)]
[UIPermission(ReportingPermissions.Export, "{$xperiencecommunity.reporting.permissions.export$}")]
[UIPermission(ReportingPermissions.ManageAccess, "{$xperiencecommunity.reporting.permissions.manageaccess$}")]
[UIPermission(ReportingPermissions.ManageSubscriptions, "{$xperiencecommunity.reporting.permissions.managesubscriptions$}")]
[UIPermission(ReportingPermissions.ManageTestTraffic, "{$xperiencecommunity.reporting.permissions.managetesttraffic$}")]
[UIPermission(ReportingPermissions.MarketingData, "{$xperiencecommunity.reporting.permissions.marketingdata$}")]
public sealed class DashboardsApplication : ApplicationPage
{
    /// <summary>The application identifier; role permissions are stored under it.</summary>
    public const string IDENTIFIER = "XperienceCommunity.Reporting.Dashboards";

    /// <summary>Opens the application with all dashboards.</summary>
    /// <param name="routes">The routes of the pages below the application.</param>
    /// <returns>The route.</returns>
    protected override Route GetDefaultRoute(IEnumerable<Route> routes)
    {
        var route = routes.First();
        route.Path = DashboardsWorkspacePage.AllSlug;
        return route;
    }
}
