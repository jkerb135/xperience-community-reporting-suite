using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// A tile's settings: one instance of each settings class of its data source or widget and of the extenders. A tile stores them together in one
/// JSON object, which works because the registry refuses settings of the same name.
/// </summary>
/// <param name="all">The instances, the data source's or widget's own first.</param>
/// <param name="ownType">The settings class of the data source or widget; null when it has none.</param>
internal sealed class TileSettings(IReadOnlyList<object> all, Type? ownType)
{
    /// <summary>Gets the instances, the data source's or widget's own first, then the extenders' in the order they run.</summary>
    public IReadOnlyList<object> All { get; } = all;

    /// <summary>Gets the settings of the data source or properties of the widget; null when it has none.</summary>
    public object? Own => Of(ownType);

    /// <summary>Gets the settings of the extenders.</summary>
    public IEnumerable<object> OfExtenders => All.Where(settings => settings.GetType() != ownType);

    /// <summary>Gives new settings, with every default.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <returns>The settings.</returns>
    public static TileSettings Defaults(ReportComponentRegistration component) =>
        new([.. component.SettingsTypes.Select(type => Activator.CreateInstance(type)!)], component.SettingsType);

    /// <summary>Reads the settings a tile stores.</summary>
    /// <param name="json">The stored JSON; null or blank for a tile never configured, which has the defaults.</param>
    /// <param name="component">The tile's data source or widget.</param>
    /// <param name="settings">The settings; the defaults when they can't be read.</param>
    /// <returns>False when the JSON can't be read into every settings class.</returns>
    public static bool TryRead(string? json, ReportComponentRegistration component, out TileSettings settings)
    {
        settings = Defaults(component);
        var read = new List<object>();
        foreach (var (type, defaults) in component.SettingsTypes.Zip(settings.All))
        {
            if (!TileSettingsJson.TryRead(json, type, out object? stored))
            {
                return false;
            }

            read.Add(stored ?? defaults);
        }

        settings = new TileSettings(read, component.SettingsType);
        return true;
    }

    /// <summary>Finds the instance of a settings class.</summary>
    /// <param name="type">The class, or null.</param>
    /// <returns>The instance; null when the tile has no settings of the class.</returns>
    public object? Of(Type? type) => All.FirstOrDefault(settings => settings.GetType() == type);
}
