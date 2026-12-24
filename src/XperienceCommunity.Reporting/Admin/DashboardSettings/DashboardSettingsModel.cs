using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>The fields of a dashboard that its create and edit forms change.</summary>
internal sealed class DashboardSettingsModel
{
    /// <summary>Gets or sets the dashboard's name.</summary>
    [TextInputComponent(Label = "{$xperiencecommunity.reporting.settings.dashboardname.label$}", Order = 1)]
    [RequiredValidationRule]
    [MaxLengthValidationRule(DashboardInfo.DisplayNameMaxLength)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of days the dashboard opens with: 7, 30 or 90.</summary>
    [RadioGroupComponent(Label = "{$xperiencecommunity.reporting.settings.defaultrange.label$}", Options = "7;{$xperiencecommunity.reporting.settings.defaultrange.7$}\r\n30;{$xperiencecommunity.reporting.settings.defaultrange.30$}\r\n90;{$xperiencecommunity.reporting.settings.defaultrange.90$}", Inline = true, Order = 2)]
    [RequiredValidationRule]
    public string DefaultRange { get; set; } = "30";

    /// <summary>Gets or sets the identifiers of the filters added to the dashboard, of those its tiles' data sources offer. Only on the edit form.</summary>
    [GeneralSelectorComponent(typeof(AddedFilterOptions), Label = "{$xperiencecommunity.reporting.settings.addedfilters.label$}", Placeholder = "{$xperiencecommunity.reporting.settings.hiddenfilters.placeholder$}",
        ExplanationText = "{$xperiencecommunity.reporting.settings.addedfilters.explanation$}",
        Order = 3)]
    public IEnumerable<string> AddedFilters { get; set; } = [];

    /// <summary>Gets or sets the identifiers of the filters the dashboard doesn't offer; its tiles load as for "All". Only on the edit form.</summary>
    [GeneralSelectorComponent(typeof(HiddenFilterOptions), Label = "{$xperiencecommunity.reporting.settings.hiddenfilters.label$}", Placeholder = "{$xperiencecommunity.reporting.settings.hiddenfilters.placeholder$}",
        ExplanationText = "{$xperiencecommunity.reporting.settings.hiddenfilters.explanation$}",
        Order = 4)]
    public IEnumerable<string> HiddenFilters { get; set; } = [];
}
