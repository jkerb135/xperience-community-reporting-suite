using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;

[assembly: UIPage(
    parentType: typeof(DashboardsApplication),
    slug: PageParameterConstants.PARAMETERIZED_SLUG,
    uiPageType: typeof(DashboardsWorkspacePage),
    name: "{$xperiencecommunity.reporting.application.name$}",
    templateName: TemplateNames.WORKSPACE,
    order: UIPageOrder.First,
    // A link that names no workspace, such as one of another module, opens all dashboards.
    ParameterDefaultValue = DashboardsWorkspacePage.AllSlug)]

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>Shows Kentico's workspace switcher above the dashboards; the workspace in the URL narrows the list and receives new dashboards.</summary>
/// <param name="access">Lists the workspaces the user can view.</param>
[UINavigation(false)]
[UIBreadcrumbs(false)]
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed class DashboardsWorkspacePage(DashboardAccess access) : Page<WorkspaceTemplateClientProperties>
{
    /// <summary>The workspace ID in the URL that stands for all dashboards.</summary>
    public const int All = 0;

    /// <summary><see cref="All"/> as part of the URL.</summary>
    public const string AllSlug = "0";

    /// <summary>The message for a workspace that is missing or that the user can't view.</summary>
    public static string MissingMessage => ReportingText.Get("workspaces.missing");

    /// <summary>Gets or sets the workspace's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardsWorkspacePage))]
    public int WorkspaceId { get; set; }

    /// <summary>The workspace must exist and the user must be able to view it.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        WorkspaceId == All || (await access.ListWorkspaces(CancellationToken.None)).Any(workspace => workspace.Id == WorkspaceId)
            ? new PageValidationResult { IsValid = true }
            : new PageValidationResult { IsValid = false, ErrorMessageKey = MissingMessage };

    /// <inheritdoc />
    public override async Task<WorkspaceTemplateClientProperties> ConfigureTemplateProperties(WorkspaceTemplateClientProperties properties)
    {
        properties.WorkspaceId = WorkspaceId;
        properties.Workspaces =
        [
            new Workspace { WorkspaceId = All, DisplayName = ReportingText.Get("workspaces.all"), Name = ReportingText.Get("workspaces.all.short") },
            .. (await access.ListWorkspaces(CancellationToken.None)).Select(workspace =>
                new Workspace { WorkspaceId = workspace.Id, DisplayName = workspace.DisplayName, Name = workspace.DisplayName }),
        ];
        return properties;
    }

    /// <inheritdoc />
    protected override Route GetDefaultRoute(IEnumerable<Route> routes) => routes.First();
}
