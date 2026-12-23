using System.Globalization;

using CMS.ContentEngine;
using CMS.DataEngine;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportFilter<ChannelFilter>(ReportingFilters.Channel, "{$xperiencecommunity.reporting.filters.channel.displayname$}")]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Narrows tiles to what happened on one channel. Derive from it to limit what a person may see.</summary>
/// <param name="channels">Reads channels.</param>
public class ChannelFilter(IInfoProvider<ChannelInfo> channels) : ReportFilter
{
    /// <summary>Gives one choice per channel. Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The choices by display name; each value is the channel's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await channels.Get()
                .Columns(nameof(ChannelInfo.ChannelID), nameof(ChannelInfo.ChannelDisplayName))
                .OrderBy(nameof(ChannelInfo.ChannelDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(channel => new ReportFilterOption(channel.ChannelID.ToString(CultureInfo.InvariantCulture), channel.ChannelDisplayName))];

    /// <summary>Names the chosen channels.</summary>
    /// <param name="values">The channels' IDs.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The channels.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([.. values.Select(value => new ReportChannel(int.Parse(value, CultureInfo.InvariantCulture)))]);
}
