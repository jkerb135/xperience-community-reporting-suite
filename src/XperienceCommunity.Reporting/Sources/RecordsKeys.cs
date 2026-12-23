using System.Globalization;
using System.Text.Json;

namespace XperienceCommunity.Reporting.Sources;

/// <summary>Names the group a bar, slice, line or country of a data source tile stands for, so the client can ask for its records without relying on labels.</summary>
internal static class RecordsKeys
{
    /// <summary>The key of a number that isn't grouped.</summary>
    public const string Everything = "{}";

    /// <summary>Writes the key of a group.</summary>
    /// <param name="fields">The fields grouped by.</param>
    /// <param name="values">The group's raw values, in the same order; more are ignored.</param>
    /// <returns>The values by the fields' identifiers, as JSON.</returns>
    public static string Of(IEnumerable<ReportField> fields, IEnumerable<object?> values) =>
        JsonSerializer.Serialize(fields.Zip(values).ToDictionary(pair => pair.First.Identifier, pair => Text(pair.Second)));

    /// <summary>Reads a key the client sent.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The values by identifier; null when it isn't a key.</returns>
    public static IReadOnlyDictionary<string, string?>? Read(string key)
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(key);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Gives a group's raw value as text that SQL Server converts back to the same value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text in the invariant culture; null for null.</returns>
    public static string? Text(object? value) => value switch
    {
        null => null,
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime time => time.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };
}
