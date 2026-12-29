using System.Text.Json;
using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Traffic;

/// <summary>Whether any or all of the parts of a rule or a group must match.</summary>
internal enum TrafficMatch
{
    /// <summary>One part is enough.</summary>
    Any,

    /// <summary>Every part must match.</summary>
    All,
}

/// <summary>How a condition compares its field with its values.</summary>
internal enum TrafficOperator
{
    /// <summary>The field has one of the values.</summary>
    Is,

    /// <summary>The field has a value, and it is none of these.</summary>
    IsNot,

    /// <summary>The name people see contains the text.</summary>
    Contains,

    /// <summary>The name people see starts with the text.</summary>
    StartsWith,

    /// <summary>The name people see ends with the text.</summary>
    EndsWith,
}

/// <summary>One condition of the rule.</summary>
/// <param name="Field">The identifier of the filter that the field offers to dashboards.</param>
/// <param name="Operator">How the field is compared.</param>
/// <param name="Values">The values, at least one; one text for an operator that compares a part of the name.</param>
internal sealed record TrafficCondition(string Field, TrafficOperator Operator, IReadOnlyList<string> Values);

/// <summary>Conditions that count together.</summary>
/// <param name="Match">Whether any or all of them must match.</param>
/// <param name="Conditions">The conditions, at least one.</param>
internal sealed record TrafficGroup(TrafficMatch Match, IReadOnlyList<TrafficCondition> Conditions);

/// <summary>Which activities are test traffic, which every number leaves out.</summary>
/// <param name="Match">Whether any or all of the groups must match.</param>
/// <param name="Groups">The groups, at least one.</param>
internal sealed record TrafficRule(TrafficMatch Match, IReadOnlyList<TrafficGroup> Groups)
{
    // Strict, because a part that is skipped would let test traffic into the numbers without a word.
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Reads a rule.</summary>
    /// <param name="text">The JSON; null or blank for none.</param>
    /// <returns>The rule; null when there is none or it has no groups.</returns>
    /// <exception cref="JsonException">When the text isn't a complete rule.</exception>
    public static TrafficRule? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var rule = JsonSerializer.Deserialize<TrafficRule>(text, json) ?? throw new JsonException("The rule is null.");
        bool isComplete = rule.Groups.All(group => group is { Conditions.Count: > 0 } && group.Conditions.All(IsComplete));
        return !isComplete ? throw new JsonException("A group or a condition of the rule is incomplete.") : rule.Groups.Count == 0 ? null : rule;
    }

    /// <summary>Writes the rule. The same rule always gives the same text.</summary>
    /// <returns>The JSON.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, json);

    /// <summary>Tells whether a condition has a field and the values its operator needs.</summary>
    /// <param name="condition">The condition; null in a broken rule.</param>
    /// <returns>False when something is missing.</returns>
    private static bool IsComplete(TrafficCondition? condition) =>
        condition is { Values.Count: > 0 }
        && !string.IsNullOrWhiteSpace(condition.Field)
        && !condition.Values.Any(string.IsNullOrWhiteSpace)
        && (condition.Operator is TrafficOperator.Is or TrafficOperator.IsNot || condition.Values.Count == 1);
}
