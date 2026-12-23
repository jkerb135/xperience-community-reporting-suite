using CMS.Activities;

using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of an Activities tile.</summary>
public sealed class ActivitiesSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the activity type to count, for example <c>pagevisit</c>; null or empty for every type.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.sources.activities.settings.activitytype.label$}", DataProviderType = typeof(ActivityTypeOptions), Placeholder = "{$xperiencecommunity.reporting.sources.activities.settings.activitytype.placeholder$}", Order = 1)]
    public string? ActivityType { get; set; }

    /// <summary>Gets or sets the GUIDs of the pages to count, the same on every environment, for page visits and landing pages only; empty for every page.</summary>
    [GeneralSelectorComponent(typeof(ActivityPageOptions), Label = "{$xperiencecommunity.reporting.sources.activities.settings.pages.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.activities.settings.pages.explanation$}", Order = 2)]
    [VisibleForPageActivities(nameof(ActivityType))]
    public IEnumerable<string> Pages { get; set; } = [];

    /// <summary>Gets or sets the code names of the forms to count, for form submissions only; empty for every form.</summary>
    [GeneralSelectorComponent(typeof(FormSubmissionsFormOptions), Label = "{$xperiencecommunity.reporting.sources.activities.settings.forms.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.activities.settings.forms.explanation$}", Order = 3)]
    [VisibleIfEqualTo(nameof(ActivityType), PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase)]
    public IEnumerable<string> Forms { get; set; } = [];

    /// <summary>Gets or sets whether to leave out visits that came from a page of the site's own website channels, for page visits and landing pages only.</summary>
    [CheckBoxComponent(Label = "{$xperiencecommunity.reporting.sources.activities.settings.leaveoutmyownsites.label$}", ExplanationText = "{$xperiencecommunity.reporting.sources.activities.settings.leaveoutmyownsites.explanation$}", Order = 4)]
    [VisibleForPageActivities(nameof(ActivityType))]
    public bool LeaveOutOwnSites { get; set; }

    /// <summary>Tells whether activities of a type happen on a page that can be chosen.</summary>
    /// <param name="activityType">The type's code name, or null for every type.</param>
    /// <returns>True for page visits and landing pages.</returns>
    internal static bool HasPages(string? activityType) =>
        string.Equals(activityType, PredefinedActivityType.PAGE_VISIT, StringComparison.OrdinalIgnoreCase)
        || string.Equals(activityType, PredefinedActivityType.LANDING_PAGE, StringComparison.OrdinalIgnoreCase);
}
