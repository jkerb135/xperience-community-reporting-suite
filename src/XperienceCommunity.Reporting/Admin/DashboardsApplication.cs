using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.DashboardListing;

[assembly: UIApplication(
    identifier: DashboardsApplication.IDENTIFIER,
    type: typeof(DashboardsApplication),
    slug: "dashboards",
    name: "Dashboards",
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
[UIPermission(ReportingPermissions.Export, "Export")]
[UIPermission(ReportingPermissions.ManageAccess, "Manage access")]
[UIPermission(ReportingPermissions.ManageSubscriptions, "Manage subscriptions")]
[UIPermission(ReportingPermissions.MarketingData, "Marketing data")]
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
