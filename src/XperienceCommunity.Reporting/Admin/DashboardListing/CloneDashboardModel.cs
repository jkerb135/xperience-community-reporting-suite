using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>The dialog that copies a dashboard.</summary>
[CommandConfirmationModel]
internal sealed class CloneDashboardModel
{
    /// <summary>Gets or sets the copy's name; empty for the original's name followed by " (copy)".</summary>
    [TextInputComponent(Label = "Name", Order = 1, ExplanationText = "Leave empty to use the dashboard's name followed by \"(copy)\".")]
    [MaxLengthValidationRule(DashboardInfo.DisplayNameMaxLength)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the ID of the workspace whose users can open the copy, or <see cref="WorkspaceOptions.Shared"/>.</summary>
    [DropDownComponent(Label = "Workspace", DataProviderType = typeof(WorkspaceOptions), Order = 2,
        ExplanationText = "Shared: everyone who can open Dashboards sees it. A workspace: only people who can view that workspace in Content hub or Forms.")]
    [RequiredValidationRule]
    public string Workspace { get; set; } = string.Empty;
}
