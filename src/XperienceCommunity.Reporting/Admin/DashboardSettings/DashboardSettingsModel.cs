using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>The fields of a dashboard that its create and edit forms change.</summary>
internal sealed class DashboardSettingsModel
{
    /// <summary>Gets or sets the dashboard's name.</summary>
    [TextInputComponent(Label = "Name", Order = 1)]
    [RequiredValidationRule]
    [MaxLengthValidationRule(DashboardInfo.DisplayNameMaxLength)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of days the dashboard opens with: 7, 30 or 90.</summary>
    [RadioGroupComponent(Label = "Default range", Options = "7;7 days\r\n30;30 days\r\n90;90 days", Inline = true, Order = 2)]
    [RequiredValidationRule]
    public string DefaultRange { get; set; } = "30";

    /// <summary>Gets or sets the ID of the workspace whose users can open the dashboard, or <see cref="WorkspaceOptions.Shared"/>.</summary>
    [DropDownComponent(Label = "Workspace", DataProviderType = typeof(WorkspaceOptions), Order = 3,
        ExplanationText = "Shared: everyone who can open Dashboards sees it. A workspace: only people who can view that workspace in Content hub or Forms.")]
    [RequiredValidationRule]
    public string Workspace { get; set; } = WorkspaceOptions.Shared;
}
