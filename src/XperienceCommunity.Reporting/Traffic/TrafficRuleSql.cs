using CMS.DataEngine;

using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Traffic;

/// <summary>Writes the test traffic rule as SQL.</summary>
internal static class TrafficRuleSql
{
    /// <summary>Leaves out the rows the rule matches.</summary>
    /// <param name="where">Collects the condition.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="schema">The data source's description with its extenders, whose dimensions are the rule's fields.</param>
    /// <param name="source">The data source.</param>
    public static void LeaveOut(WhereCondition where, TrafficRule rule, ReportSourceSchema schema, ILeavesOutTestTraffic source)
    {
        var matching = Join(rule.Match, rule.Groups.Select(group =>
            Join(group.Match, group.Conditions.Select(condition => Write(condition, schema.FindOffered(condition.Field), source)))));

        // A comparison with a missing value is neither true nor false in SQL, and its opposite isn't either. CASE keeps those rows.
        where.Where($"CASE WHEN {matching.WhereCondition} THEN 1 ELSE 0 END = 0", matching.Parameters);
    }

    /// <summary>Joins conditions, each in brackets of its own.</summary>
    /// <param name="match">Whether any or all must match.</param>
    /// <param name="parts">The conditions.</param>
    /// <returns>The joined condition.</returns>
    private static WhereCondition Join(TrafficMatch match, IEnumerable<WhereCondition> parts)
    {
        var joined = new WhereCondition();
        foreach (var part in parts)
        {
            joined = match == TrafficMatch.Any ? joined.Or(part) : joined.And(part);
        }

        return joined;
    }

    /// <summary>Writes one condition.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="field">Its field; null when the extender that added it is gone.</param>
    /// <param name="source">The data source.</param>
    /// <returns>The condition, which a row without a value never meets.</returns>
    private static WhereCondition Write(TrafficCondition condition, ReportField? field, ILeavesOutTestTraffic source)
    {
        var where = new WhereCondition();
        if (field is null)
        {
            return where.Where("0 = 1");
        }

        string value = $"({field.FilterSql})";
        string name = $"({field.Sql})";
        string pattern = SqlHelper.EscapeLikeQueryPatterns(condition.Values[0]);
        where = condition.Operator switch
        {
            // An empty text is no value either.
            TrafficOperator.Is => where.WhereIn(value, [.. condition.Values]),
            TrafficOperator.IsNot => where.WhereNotIn(value, [.. condition.Values]).Where($"CONVERT(nvarchar(max), {value}) <> ''"),
            TrafficOperator.Contains => where.WhereLike(name, $"%{pattern}%"),
            TrafficOperator.StartsWith => where.WhereLike(name, $"{pattern}%"),
            TrafficOperator.EndsWith => where.WhereLike(name, $"%{pattern}"),
            _ => throw new InvalidOperationException($"The operator {condition.Operator} isn't known."),
        };
        source.ExceptOwnSites(where, condition.Field);
        return where;
    }
}
