using System.Text.Json;
using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>What a view does with a dashboard filter.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ViewFilterMode>))]
internal enum ViewFilterMode
{
    /// <summary>The view opens with the values; its people can choose others.</summary>
    Preset,

    /// <summary>The view shows only the values; nobody can choose others in it.</summary>
    Locked,

    /// <summary>The view doesn't have the filter: nobody can filter it by that, also not by selecting a chart item.</summary>
    Excluded,

    /// <summary>The view opens at "All" although the dashboard opens with values; its people can choose some.</summary>
    All,
}

/// <summary>A view's rule for one dashboard filter. A filter without a rule is open and starts as the dashboard does: with the dashboard's values, or at "All".</summary>
/// <param name="Mode">What the view does with the values.</param>
/// <param name="Values">The filter's values: none for <see cref="ViewFilterMode.Excluded"/> and <see cref="ViewFilterMode.All"/>, at least one otherwise.</param>
internal sealed record ViewFilterRule([property: JsonPropertyName("mode")] ViewFilterMode Mode, [property: JsonPropertyName("values")] IReadOnlyList<string> Values);

/// <summary>What a tile does with a dashboard filter instead of following it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TileFilterMode>))]
internal enum TileFilterMode
{
    /// <summary>The tile shows all data, whatever people choose.</summary>
    Ignore,

    /// <summary>The tile always uses its own values, whatever people choose.</summary>
    Fixed,
}

/// <summary>A tile's rule for one dashboard filter. A tile without a rule follows the dashboard.</summary>
/// <param name="Mode">What the tile does.</param>
/// <param name="Values">The filter's values; at least one for <see cref="TileFilterMode.Fixed"/>, none otherwise.</param>
internal sealed record TileFilterRule([property: JsonPropertyName("mode")] TileFilterMode Mode, [property: JsonPropertyName("values")] IReadOnlyList<string> Values);

/// <summary>Works out which values a filter has, from what a person chose, the dashboard, the view and the tile. The only place that decides their order.</summary>
internal static class FilterRules
{
    /// <summary>Reads the rules a tile stores.</summary>
    /// <param name="json">The JSON <see cref="Write"/> gave; null or empty for none.</param>
    /// <returns>The rules by filter identifier, whose case doesn't matter.</returns>
    /// <exception cref="JsonException">When the JSON was damaged outside the library, so that loading fails instead of showing more than it should.</exception>
    public static IReadOnlyDictionary<string, TileFilterRule> Read(string? json) =>
        new Dictionary<string, TileFilterRule>(string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<Dictionary<string, TileFilterRule>>(json) ?? [], StringComparer.OrdinalIgnoreCase);

    /// <summary>Writes the rules of a tile, always in the same order, so equal rules give equal text.</summary>
    /// <param name="rules">The rules by filter identifier.</param>
    /// <returns>The JSON; null for no rules.</returns>
    public static string? Write(IReadOnlyDictionary<string, TileFilterRule> rules) =>
        rules.Count == 0 ? null : JsonSerializer.Serialize(new SortedDictionary<string, TileFilterRule>(rules.ToDictionary(), StringComparer.OrdinalIgnoreCase));

    /// <summary>Tells whether the dashboard's or view's value of a filter reaches a tile: it has no rule of its own, or the view locks the filter.</summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <returns>True when it does.</returns>
    public static bool Reaches(string identifier, StoredTile tile, StoredView? view) =>
        tile.FindFilter(identifier) is null || view?.FindFilter(identifier)?.Mode == ViewFilterMode.Locked;

    /// <summary>Tells whether people can filter by a filter: the dashboard follows it, and the view doesn't leave it out.</summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="dashboard">The dashboard; null when it is gone, which leaves nothing out.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <returns>True when a chosen value applies. What a lock or a tile sets applies without it.</returns>
    public static bool Follows(string identifier, StoredDashboard? dashboard, StoredView? view) =>
        dashboard?.Follows(identifier) != false && view?.FindFilter(identifier)?.Mode != ViewFilterMode.Excluded;

    /// <summary>
    /// Finds what sets a filter besides the person and the tile: the view's rule, or for a filter the view has no rule for, the values the dashboard opens with.
    /// </summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="dashboard">The dashboard; null when it is gone.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <returns>The rule, the dashboard's values as a preset; null when the filter opens at "All".</returns>
    public static ViewFilterRule? Find(string identifier, StoredDashboard? dashboard, StoredView? view) =>
        view?.FindFilter(identifier) is { } rule ? (rule.Mode == ViewFilterMode.All ? null : rule)
        : dashboard?.FindValues(identifier) is { } values ? new ViewFilterRule(ViewFilterMode.Preset, values)
        : null;

    /// <summary>
    /// Finds a filter's values. A view's lock comes before everything else, also for a filter the dashboard doesn't have or the tile ignores; a tile with
    /// fixed values keeps those of them the lock has. Otherwise the tile's own rule applies, then a filter nobody can filter the dashboard or the view by is at "All", and what the person
    /// chose comes before the view's preset, which comes before the values the dashboard opens with. What the person is limited to isn't applied here.
    /// </summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="chosen">The chosen values by filter identifier: an empty list for "All", nothing for a filter the person left as it was.</param>
    /// <param name="dashboard">The dashboard; null when it is gone.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <param name="tile">The tile; null for what the dashboard as a whole is at.</param>
    /// <returns>The values, null for "All" and empty for none; and whether the person chose them, so they still have to be checked.</returns>
    public static (IReadOnlyList<string>? Values, bool IsChosen) Apply(string identifier, IReadOnlyDictionary<string, IReadOnlyList<string>> chosen,
        StoredDashboard? dashboard, StoredView? view, StoredTile? tile = null)
    {
        var rule = Find(identifier, dashboard, view);
        var own = tile?.FindFilter(identifier);
        if (rule?.Mode == ViewFilterMode.Locked)
        {
            return (own?.Mode == TileFilterMode.Fixed ? [.. own.Values.Intersect(rule.Values, StringComparer.Ordinal)] : rule.Values, false);
        }

        if (own is not null)
        {
            return (own.Mode == TileFilterMode.Fixed ? own.Values : null, false);
        }

        if (!Follows(identifier, dashboard, view))
        {
            return (null, false);
        }

        return chosen.TryGetValue(identifier, out var values) && values is not null
            ? (values.Count == 0 ? null : values, true)
            : (rule?.Values, false);
    }
}
