using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting;

/// <summary>
/// What a tile of a <see cref="DashboardDefinition"/> does with a dashboard filter instead of following it: <see cref="Ignored"/> or
/// <see cref="Fixed"/>.
/// </summary>
public sealed record TileFilter
{
    /// <summary>Creates the filter's rule.</summary>
    /// <param name="rule">What is stored.</param>
    internal TileFilter(TileFilterRule rule) => Rule = rule;

    /// <summary>Gets a rule that leaves the filter out: the tile shows all data, whatever people choose. A view's lock and a person's limit still apply.</summary>
    public static TileFilter Ignored { get; } = new(new TileFilterRule(TileFilterMode.Ignore, []));

    /// <summary>Gets what is stored.</summary>
    internal TileFilterRule Rule { get; }

    /// <summary>Creates a rule that always filters the tile by the same values, whatever people choose. A view's lock and a person's limit still apply.</summary>
    /// <param name="values">The filter's values, as its options have them; at least one.</param>
    /// <returns>The rule.</returns>
    public static TileFilter Fixed(params string[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new(new TileFilterRule(TileFilterMode.Fixed, FilterChoices.InOrder(values)));
    }
}
