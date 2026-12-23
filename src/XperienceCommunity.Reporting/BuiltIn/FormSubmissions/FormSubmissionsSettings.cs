using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of a Form submissions tile.</summary>
public sealed class FormSubmissionsSettings : IReportSettings
{
    /// <summary>Gets or sets the code names of the forms, the same on every environment; empty for all forms.</summary>
    [GeneralSelectorComponent(typeof(FormSubmissionsFormOptions), Label = "{$xperiencecommunity.reporting.sources.formsubmissions.settings.forms.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.formsubmissions.settings.forms.explanation$}", Order = 1)]
    public IEnumerable<string> Forms { get; set; } = [];
}
