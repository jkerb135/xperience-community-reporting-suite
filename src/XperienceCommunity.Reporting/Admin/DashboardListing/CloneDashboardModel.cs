using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>The dialog that copies a dashboard.</summary>
[CommandConfirmationModel]
internal sealed class CloneDashboardModel
{
    /// <summary>Gets or sets the copy's name; empty for the original's name followed by " (copy)".</summary>
    [TextInputComponent(Label = "{$xperiencecommunity.reporting.listing.clone.name.label$}", Order = 1, ExplanationText = "{$xperiencecommunity.reporting.listing.clone.name.explanation$}")]
    [MaxLengthValidationRule(DashboardInfo.DisplayNameMaxLength)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the ID of the workspace whose users can open the copy, or <see cref="WorkspaceOptions.Shared"/>.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.listing.workspace.label$}", DataProviderType = typeof(WorkspaceOptions), Order = 2,
        ExplanationText = "{$xperiencecommunity.reporting.listing.workspace.explanation$}")]
    [RequiredValidationRule]
    public string Workspace { get; set; } = string.Empty;
}
