using System.Globalization;

using CMS.ContentEngine;

using XperienceCommunity.Reporting.Admin.TileProperties;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The statuses of a content item for the Statuses setting.</summary>
internal sealed class ContentStatusOptions() : FixedOptions(All.Select(status => (status.Status.ToString(), status.Text)))
{
    /// <summary>Gets the statuses with their names. Kentico calls a published item with a newer version Draft too, so that one gets a name of its own.</summary>
    public static IReadOnlyList<(VersionStatus Status, string Text)> All =>
    [
        (VersionStatus.InitialDraft, ReportingText.Get("sources.contentitems.statuses.draft")),
        (VersionStatus.Draft, ReportingText.Get("sources.contentitems.statuses.changesnotpublished")),
        (VersionStatus.Published, ReportingText.Get("sources.contentitems.statuses.published")),
        (VersionStatus.Unpublished, ReportingText.Get("sources.contentitems.statuses.unpublished")),
    ];

    /// <summary>Gives the name of a status as the database holds it.</summary>
    /// <param name="status">The status, as a number.</param>
    /// <returns>The name, or the number for a status a later version of Kentico adds.</returns>
    public static string NameOf(object status)
    {
        int number = Convert.ToInt32(status, CultureInfo.InvariantCulture);
        return All.FirstOrDefault(known => (int)known.Status == number).Text ?? number.ToString(CultureInfo.InvariantCulture);
    }
}
