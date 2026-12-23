using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of a Content items tile.</summary>
public sealed class ContentItemsSettings : IReportSettings
{
    /// <summary>Gets or sets the kind of items to count: <c>Website</c>, <c>Reusable</c>, <c>Email</c> or <c>Headless</c>; null or empty for every kind.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.sources.contentitems.settings.kind.label$}", DataProviderType = typeof(ContentKindOptions), Placeholder = "{$xperiencecommunity.reporting.sources.contentitems.settings.kind.placeholder$}", Order = 1)]
    public string? Kind { get; set; }

    /// <summary>Gets or sets the code names of the content types to count; empty for every type.</summary>
    [GeneralSelectorComponent(typeof(ContentTypeOptions), Label = "{$xperiencecommunity.reporting.sources.contentitems.settings.contenttypes.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.contentitems.settings.contenttypes.explanation$}", Order = 2)]
    public IEnumerable<string> ContentTypes { get; set; } = [];

    /// <summary>Gets or sets the statuses to count: <c>InitialDraft</c>, <c>Draft</c>, <c>Published</c> or <c>Unpublished</c>; empty for every status.</summary>
    [GeneralSelectorComponent(typeof(ContentStatusOptions), Label = "{$xperiencecommunity.reporting.sources.contentitems.settings.statuses.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.contentitems.settings.statuses.explanation$}", Order = 3)]
    public IEnumerable<string> Statuses { get; set; } = [];

    /// <summary>Gets or sets the code names of the workflow steps to count; empty for every item, in a workflow or not.</summary>
    [GeneralSelectorComponent(typeof(WorkflowStepOptions), Label = "{$xperiencecommunity.reporting.sources.contentitems.settings.workflowsteps.label$}",
        ExplanationText = "{$xperiencecommunity.reporting.sources.contentitems.settings.workflowsteps.explanation$}", Order = 4)]
    public IEnumerable<string> WorkflowSteps { get; set; } = [];
}
