using CMS.Activities;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Lists the activity types for the Activity type drop-down.</summary>
/// <param name="activityTypes">Reads activity types.</param>
internal sealed class ActivityTypeOptions(IInfoProvider<ActivityTypeInfo> activityTypes) : IDropDownOptionsProvider
{
    /// <summary>Gives one option per activity type, by display name. Reads the database.</summary>
    /// <returns>The options; each value is the type's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await activityTypes.Get().OrderBy(nameof(ActivityTypeInfo.ActivityTypeDisplayName)).GetEnumerableTypedResultAsync())
            .Select(type => new DropDownOptionItem { Value = type.ActivityTypeName, Text = type.ActivityTypeDisplayName });
}
