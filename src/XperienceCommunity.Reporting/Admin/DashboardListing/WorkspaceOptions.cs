using System.Globalization;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>Lists the choices of the Move dialog's Workspace drop-down.</summary>
/// <param name="access">Lists the workspaces the user can view.</param>
internal sealed class WorkspaceOptions(DashboardAccess access) : IDropDownOptionsProvider
{
    /// <summary>The value of a dashboard without a workspace.</summary>
    public const string Shared = "0";

    /// <summary>Gives the choice to share the dashboard, then the workspaces the user can view. Reads the database.</summary>
    /// <returns>The options; the value of a workspace is its ID.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await access.ListWorkspaces(CancellationToken.None))
            .Select(workspace => new DropDownOptionItem { Value = workspace.Id.ToString(CultureInfo.InvariantCulture), Text = workspace.DisplayName })
            .Prepend(new DropDownOptionItem { Value = Shared, Text = ReportingText.Get("workspaces.shared") });
}
