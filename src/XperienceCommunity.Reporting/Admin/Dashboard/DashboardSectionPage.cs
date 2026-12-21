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
/// <param name="access">Tells whether the user can open the dashboard.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed class DashboardSectionPage(DashboardAccess access) : EditSectionPage<DashboardInfo>
{
    /// <summary>The dashboard must exist and the user must be able to open it.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await access.Find(ObjectId, CancellationToken.None) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = DashboardAccess.MissingMessage }
            : new PageValidationResult { IsValid = true };
}
