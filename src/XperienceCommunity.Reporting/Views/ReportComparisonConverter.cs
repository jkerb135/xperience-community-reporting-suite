using System.Text.Json;
using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Views;

/// <summary>
/// Reads and writes a comparison by name. Also reads true and false, which views stored when the previous period was the only choice.
/// </summary>
internal sealed class ReportComparisonConverter : JsonConverter<ReportComparison>
{
    /// <summary>Reads a comparison.</summary>
    /// <param name="reader">The JSON.</param>
    /// <param name="typeToConvert">Not used.</param>
    /// <param name="options">Not used.</param>
    /// <returns>The comparison.</returns>
    /// <exception cref="JsonException">When the value isn't the name of a comparison, true or false.</exception>
    public override ReportComparison Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.True or JsonTokenType.False)
        {
            return reader.GetBoolean() ? ReportComparison.PreviousPeriod : ReportComparison.None;
        }

        return reader.TokenType == JsonTokenType.String && Enum.TryParse<ReportComparison>(reader.GetString(), ignoreCase: true, out var comparison)
            && Enum.IsDefined(comparison) ? comparison : throw new JsonException("Not a comparison.");
    }

    /// <summary>Writes a comparison's name.</summary>
    /// <param name="writer">Receives the name.</param>
    /// <param name="value">The comparison.</param>
    /// <param name="options">Not used.</param>
    public override void Write(Utf8JsonWriter writer, ReportComparison value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}
