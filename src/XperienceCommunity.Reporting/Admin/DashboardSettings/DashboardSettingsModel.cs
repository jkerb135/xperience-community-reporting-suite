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

    /// <summary>Gets or sets the identifiers of the filters the dashboard doesn't offer; its tiles load as for "All". Only on the edit form.</summary>
    [GeneralSelectorComponent(typeof(HiddenFilterOptions), Label = "Hidden filters", Placeholder = "None",
        ExplanationText = "The Filters panel doesn't offer these, for anyone or in any view, and tiles and emails show every value. Only filters a saved tile reads are listed.",
        Order = 3)]
    public IEnumerable<string> HiddenFilters { get; set; } = [];
}
