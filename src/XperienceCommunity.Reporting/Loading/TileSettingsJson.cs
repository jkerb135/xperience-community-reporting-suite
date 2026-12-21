using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes a tile's settings JSON: a data source's settings or a custom widget's properties.</summary>
internal static class TileSettingsJson
{
    /// <summary>Field names in any case on read, camel case on write; unknown fields ignored, missing fields left at their defaults.</summary>
    private static readonly JsonSerializerOptions serializerOptions = JsonSerializerOptions.Web;

    /// <summary>Reads settings JSON into the settings or properties type.</summary>
    /// <param name="json">The stored JSON; null or blank for a tile never configured.</param>
    /// <param name="settingsType">The settings or properties type.</param>
    /// <param name="settings">The settings, or null for the defaults.</param>
    /// <returns>False when the JSON can't be read into the type.</returns>
    public static bool TryRead(string? json, Type settingsType, out object? settings)
    {
        settings = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            settings = JsonSerializer.Deserialize(json, settingsType, serializerOptions);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Writes settings as the JSON a tile stores.</summary>
    /// <param name="settings">The settings or properties.</param>
    /// <param name="settingsType">Their registered type.</param>
    /// <returns>The JSON.</returns>
    public static string Write(object settings, Type settingsType) => JsonSerializer.Serialize(settings, settingsType, serializerOptions);

    /// <summary>Lists the settings a tile stores.</summary>
    /// <param name="settingsType">The settings or properties type.</param>
    /// <returns>The writable properties, by the names their JSON uses.</returns>
    public static IReadOnlyList<JsonPropertyInfo> Fields(Type settingsType) =>
        [.. serializerOptions.GetTypeInfo(settingsType).Properties.Where(field => field.Get is not null && field.Set is not null)];

    /// <summary>Tells whether a type is stored as a JSON object with a property for each of its members.</summary>
    /// <param name="type">The type.</param>
    /// <returns>False for a single value, a collection, or a type with a converter of its own.</returns>
    public static bool IsObject(Type type) => serializerOptions.GetTypeInfo(type).Kind == JsonTypeInfoKind.Object;

    /// <summary>Gives one setting's value as the JSON a tile stores.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The setting's type.</param>
    /// <returns>The JSON.</returns>
    public static JsonElement ToElement(object? value, Type type) => JsonSerializer.SerializeToElement(value, type, serializerOptions);

    /// <summary>Describes the JSON of a setting's type.</summary>
    /// <param name="type">The setting's type.</param>
    /// <returns>The JSON schema.</returns>
    public static JsonNode Schema(Type type) => serializerOptions.GetJsonSchemaAsNode(type);
}
