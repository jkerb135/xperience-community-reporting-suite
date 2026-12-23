using CMS.EmailEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.EmailReports;

[assembly: UIPage(
    parentType: typeof(DashboardListingPage),
    slug: PageParameterConstants.PARAMETERIZED_SLUG,
    uiPageType: typeof(DashboardSectionPage),
    name: "{$xperiencecommunity.reporting.dashboard.name$}",
    templateName: TemplateNames.SIDE_NAVIGATION_LAYOUT,
    order: UIPageOrder.NoOrder)]

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// One dashboard's pages with the menu on the right that switches between them. It opens on the first one, the tiles. Kentico leaves out
/// pages the user has no permission for, and the whole menu when one page is left.
/// </summary>
/// <param name="access">Tells whether the user can open the dashboard.</param>
/// <param name="options">Whether dashboards are sent by email.</param>
/// <param name="emails">Tells whether the site can send email.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed class DashboardSectionPage(DashboardAccess access, IOptions<ReportingOptions> options, IEmailService emails) : EditSectionPage<DashboardInfo>
{
    /// <summary>The dashboard must exist and the user must be able to open it.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await access.Find(ObjectId, CancellationToken.None) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = DashboardAccess.MissingMessage }
            : new PageValidationResult { IsValid = true };

    /// <summary>Leaves Subscriptions out of the menu on a site that doesn't send dashboards by email.</summary>
    /// <param name="properties">The template's properties, with the menu.</param>
    /// <returns>The properties.</returns>
    public override async Task<TemplateClientProperties> ConfigureTemplateProperties(TemplateClientProperties properties)
    {
        var configured = await base.ConfigureTemplateProperties(properties);
        if (!EmailSubscriptions.IsOn(options.Value, emails) && configured.Navigation?.Items is { } items)
        {
            configured.Navigation.Items = [.. items.Where(item => item.Path?.EndsWith(SubscriptionsPage.Slug, StringComparison.Ordinal) != true)];
        }

        return configured;
    }
}
