using System.Text.Json;
using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Results;

/// <summary>Writes a table's cells for the client: a moment as <c>{"time": …}</c> in UTC and a day as <c>{"day": …}</c>, so it can tell them from text; anything else as it is.</summary>
internal sealed class ResultCellConverter : JsonConverter<object>
{
    /// <summary>Not supported: results only go to the client.</summary>
    /// <param name="reader">Not used.</param>
    /// <param name="typeToConvert">Not used.</param>
    /// <param name="options">Not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException();

    /// <summary>Writes a cell.</summary>
    /// <param name="writer">Receives the JSON.</param>
    /// <param name="value">The cell.</param>
    /// <param name="options">The options of the result.</param>
    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case DateTimeOffset time:
                writer.WriteStartObject();
                writer.WriteString("time", time.UtcDateTime);
                writer.WriteEndObject();
                break;
            case DateOnly day:
                writer.WriteStartObject();
                writer.WriteString("day", day.ToString("O"));
                writer.WriteEndObject();
                break;
            default:
                JsonSerializer.Serialize(writer, value, value.GetType(), options);
                break;
        }
    }
}
