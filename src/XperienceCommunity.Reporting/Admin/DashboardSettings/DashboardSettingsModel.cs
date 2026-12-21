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
}
