using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Shows a setting only while the chosen activity type has pages.</summary>
/// <param name="propertyName">The setting that holds the activity type.</param>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class VisibleForPageActivitiesAttribute(string propertyName) : VisibilityConditionWithDependencyAttribute(propertyName);

/// <summary>Checks the activity type for <see cref="VisibleForPageActivitiesAttribute"/>.</summary>
[VisibilityConditionAttribute(typeof(VisibleForPageActivitiesAttribute))]
internal sealed class PageActivitiesVisibilityCondition : VisibilityConditionWithDependency
{
    /// <inheritdoc />
    public override bool Evaluate(IFormFieldValueProvider formFieldValueProvider) =>
        formFieldValueProvider.TryGet<string>(Properties.PropertyName, out string? activityType) && ActivitiesSettings.HasPages(activityType);
}
