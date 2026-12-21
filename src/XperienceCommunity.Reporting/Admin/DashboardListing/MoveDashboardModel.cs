using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>The dialog that moves a dashboard to another workspace.</summary>
[CommandConfirmationModel]
internal sealed class MoveDashboardModel
{
    /// <summary>Gets or sets the ID of the workspace whose users can open the dashboard, or <see cref="WorkspaceOptions.Shared"/>.</summary>
    [DropDownComponent(Label = "Workspace", DataProviderType = typeof(WorkspaceOptions), Order = 1,
        ExplanationText = "Shared: everyone who can open Dashboards sees it. A workspace: only people who can view that workspace in Content hub or Forms.")]
    [RequiredValidationRule]
    public string Workspace { get; set; } = string.Empty;
}
