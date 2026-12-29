using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Traffic;

/// <summary>Stores the rule through Kentico's info provider. Reads it once per request.</summary>
/// <param name="rules">The provider.</param>
internal sealed class TrafficRuleStore(IInfoProvider<TrafficRuleInfo> rules) : ITrafficRuleStore
{
    private (bool IsRead, string? Rule) known;

    /// <inheritdoc />
    public async Task<string?> Read(CancellationToken cancellationToken)
    {
        if (!known.IsRead)
        {
            known = (true, (await Find(cancellationToken))?.TrafficRuleConditions);
        }

        return known.Rule;
    }

    /// <inheritdoc />
    public async Task Save(string rule, CancellationToken cancellationToken)
    {
        var info = await Find(cancellationToken) ?? new TrafficRuleInfo { TrafficRuleName = TrafficRuleInfo.OnlyName };
        info.TrafficRuleConditions = rule;
        await rules.SetAsync(info, cancellationToken);
        known = (true, rule);
    }

    /// <summary>Reads the one object.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The object; null before the first rule is saved.</returns>
    private async Task<TrafficRuleInfo?> Find(CancellationToken cancellationToken) =>
        (await rules.Get()
            .WhereEquals(nameof(TrafficRuleInfo.TrafficRuleName), TrafficRuleInfo.OnlyName)
            .TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .FirstOrDefault();
}
