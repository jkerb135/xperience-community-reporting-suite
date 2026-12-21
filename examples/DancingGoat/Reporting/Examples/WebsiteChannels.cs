#nullable enable

using CMS.ContentEngine;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace DancingGoat.Reporting.Examples;

/// <summary>Limits a channel selector to website channels.</summary>
public sealed class WebsiteChannels : IObjectSelectorWhereConditionProvider
{
    /// <summary>Gives the condition that keeps only website channels.</summary>
    /// <returns>The condition.</returns>
    public WhereCondition Get() => new WhereCondition().WhereEquals(nameof(ChannelInfo.ChannelType), nameof(ChannelType.Website));
}
