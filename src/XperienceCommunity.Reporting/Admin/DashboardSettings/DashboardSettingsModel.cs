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

    /// <summary>Gets or sets the identifiers of the filters people can choose on the dashboard. Only on the edit form.</summary>
    [GeneralSelectorComponent(typeof(FilterOptions), Label = "{$xperiencecommunity.reporting.settings.filters.label$}", Placeholder = "{$xperiencecommunity.reporting.settings.filters.placeholder$}",
        ExplanationText = "{$xperiencecommunity.reporting.settings.filters.explanation$}",
        Order = 3)]
    public IEnumerable<string> Filters { get; set; } = [];

    /// <summary>Gets or sets whether selecting a chart item filters the dashboard also by a filter it doesn't have. Only on the edit form; a new dashboard starts with it.</summary>
    [CheckBoxComponent(Label = "{$xperiencecommunity.reporting.settings.filterbyanyitem.label$}", ExplanationText = "{$xperiencecommunity.reporting.settings.filterbyanyitem.explanation$}", Order = 4)]
    public bool FilterByAnyItem { get; set; } = true;
}
