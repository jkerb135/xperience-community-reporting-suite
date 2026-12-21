using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Data;

[assembly: UIPage(
    parentType: typeof(DashboardListingPage),
    slug: PageParameterConstants.PARAMETERIZED_SLUG,
    uiPageType: typeof(DashboardSectionPage),
    name: "Dashboard",
    templateName: TemplateNames.SIDE_NAVIGATION_LAYOUT,
    order: UIPageOrder.NoOrder)]

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// One dashboard's pages with the menu on the right that switches between them. It opens on the first one, the tiles. Kentico leaves out
/// pages the user has no permission for, and the whole menu when one page is left.
/// </summary>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed class DashboardSectionPage : EditSectionPage<DashboardInfo>
{
    /// <summary>The dashboard must exist.</summary>
    /// <returns>Invalid when it doesn't.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await GetInfoObject() is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = "This dashboard no longer exists." }
            : new PageValidationResult { IsValid = true };
}
