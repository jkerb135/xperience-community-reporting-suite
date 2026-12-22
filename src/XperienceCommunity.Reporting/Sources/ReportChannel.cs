using Kentico.Xperience.Admin.Base.UIPages;

namespace XperienceCommunity.Reporting;

/// <summary>
/// A channel a tile reads pages, emails or headless items from, which belong to no workspace. Adding the tile takes access to the channel and, for
/// a website channel, the Read permission for all of its pages.
/// </summary>
/// <param name="ChannelId">The channel's ID (<c>ChannelInfo.ChannelID</c>).</param>
public sealed record ReportChannel(int ChannelId) : ReportWorkspace(typeof(ChannelTypeChannelsApplication), 0);
