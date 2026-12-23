using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>What a text tile shows.</summary>
public sealed class TextTileProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets the text, with its line breaks; markup shows as typed.</summary>
    [TextAreaComponent(Label = "{$xperiencecommunity.reporting.widgets.text.settings.text.label$}",
        ExplanationText = "{$xperiencecommunity.reporting.widgets.text.settings.text.explanation$}", MinRowsNumber = 8, MaxRowsNumber = 20, Order = 1)]
    [RequiredValidationRule]
    [MaxLengthValidationRule(TextResult.MaxLength)]
    public string Text { get; set; } = string.Empty;
}
