using CMS.ContentEngine;

using XperienceCommunity.Reporting.Admin.TileProperties;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The statuses of a content item for the Statuses setting.</summary>
internal sealed class ContentStatusOptions() : FixedOptions(All.Select(status => (status.Status.ToString(), status.Text)))
{
    /// <summary>Gets the statuses with their names. Kentico calls a published item with a newer version Draft too, so that one gets a name of its own.</summary>
    public static IReadOnlyList<(VersionStatus Status, string Text)> All { get; } =
    [
        (VersionStatus.InitialDraft, "Draft"),
        (VersionStatus.Draft, "Changes not published"),
        (VersionStatus.Published, "Published"),
        (VersionStatus.Unpublished, "Unpublished"),
    ];
}
