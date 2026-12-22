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
}

/// <summary>A view's rule for one dashboard filter. A filter without a rule is open and starts at "All".</summary>
/// <param name="Mode">What the view does with the values.</param>
/// <param name="Values">The filter's values; at least one.</param>
internal sealed record ViewFilterRule([property: JsonPropertyName("mode")] ViewFilterMode Mode, [property: JsonPropertyName("values")] IReadOnlyList<string> Values);

/// <summary>Works out which values a filter has, from what a person chose, the dashboard and the view. The only place that decides their order.</summary>
internal static class FilterRules
{
    /// <summary>
    /// Finds a filter's values. A view's lock comes before everything else, also for a filter the dashboard hides. Otherwise a hidden filter is
    /// at "All", and what the person chose comes before the view's preset. What the person is limited to isn't applied here.
    /// </summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="chosen">The chosen values by filter identifier: an empty list for "All", nothing for a filter the person left as it was.</param>
    /// <param name="dashboard">The dashboard; null when it is gone.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <returns>The values, null for "All"; and whether the person chose them, so they still have to be checked.</returns>
    public static (IReadOnlyList<string>? Values, bool IsChosen) Apply(string identifier, IReadOnlyDictionary<string, IReadOnlyList<string>> chosen,
        StoredDashboard? dashboard, StoredView? view)
    {
        var rule = view?.FindFilter(identifier);
        if (rule?.Mode == ViewFilterMode.Locked)
        {
            return (rule.Values, false);
        }

        if (dashboard?.Hides(identifier) == true)
        {
            return (null, false);
        }

        return chosen.TryGetValue(identifier, out var values) && values is not null
            ? (values.Count == 0 ? null : values, true)
            : (rule?.Values, false);
    }
}
