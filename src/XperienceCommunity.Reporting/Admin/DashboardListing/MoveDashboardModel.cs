using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>The dialog that moves a dashboard to another workspace.</summary>
[CommandConfirmationModel]
internal sealed class MoveDashboardModel
{
    /// <summary>Gets or sets the ID of the workspace whose users can open the dashboard, or <see cref="WorkspaceOptions.Shared"/>.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.listing.workspace.label$}", DataProviderType = typeof(WorkspaceOptions), Order = 1,
        ExplanationText = "{$xperiencecommunity.reporting.listing.workspace.explanation$}")]
    [RequiredValidationRule]
    public string Workspace { get; set; } = string.Empty;
}
