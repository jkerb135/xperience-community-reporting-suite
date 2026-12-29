namespace XperienceCommunity.Reporting.Traffic;

/// <summary>Stores the site's test traffic rule.</summary>
internal interface ITrafficRuleStore
{
    /// <summary>Reads the rule.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The JSON as stored; null or empty when there is none.</returns>
    public Task<string?> Read(CancellationToken cancellationToken);

    /// <summary>Replaces the rule.</summary>
    /// <param name="rule">The JSON; empty for none.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    public Task Save(string rule, CancellationToken cancellationToken);
}
