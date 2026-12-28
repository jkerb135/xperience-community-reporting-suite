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
    /// <returns>The choices by display name; each value is the channel's code name, which is the same in every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await channels.Get()
                .Columns(nameof(ChannelInfo.ChannelName), nameof(ChannelInfo.ChannelDisplayName))
                .OrderBy(nameof(ChannelInfo.ChannelDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(channel => new ReportFilterOption(channel.ChannelName, channel.ChannelDisplayName))];

    /// <summary>Names the chosen channels. Reads the database.</summary>
    /// <param name="values">The channels' code names.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The channels; none when they were deleted.</returns>
    public override async Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        [.. (await channels.Get()
                .Columns(nameof(ChannelInfo.ChannelID))
                .WhereIn(nameof(ChannelInfo.ChannelName), [.. values])
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(channel => new ReportChannel(channel.ChannelID))];
}
