using System.Text.Json;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes a tile's settings JSON: a data source's settings or a custom widget's properties.</summary>
internal static class TileSettingsJson
{
    /// <summary>Field names in any case on read, camel case on write; unknown fields ignored, missing fields left at their defaults.</summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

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
            settings = JsonSerializer.Deserialize(json, settingsType, Json);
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
    public static string Write(object settings, Type settingsType) => JsonSerializer.Serialize(settings, settingsType, Json);
}
