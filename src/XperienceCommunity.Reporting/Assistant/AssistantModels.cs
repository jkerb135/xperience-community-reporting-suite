using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Assistant;

/// <summary>A data source or widget an assistant can put on a tile.</summary>
/// <param name="Identifier">The identifier tiles name it by.</param>
/// <param name="Kind">"dataSource" or "widget".</param>
/// <param name="Name">The name shown to admin users.</param>
/// <param name="Description">The description, or null.</param>
/// <param name="Views">The views a data source offers; null for a widget.</param>
/// <param name="Measures">A data source's measures; null for a widget.</param>
/// <param name="Fields">The fields a data source can group by; null for a widget.</param>
/// <param name="HasSettings">Whether its tiles have settings.</param>
/// <param name="Filters">The dashboard filters it reads.</param>
/// <param name="DefaultWidth">The width of a new tile in columns.</param>
/// <param name="DefaultHeight">The height of a new tile in rows.</param>
/// <param name="MinWidth">The smallest width in columns.</param>
/// <param name="MinHeight">The smallest height in rows.</param>
/// <param name="Availability">With which contact model it works.</param>
/// <param name="AvailableOnThisSite">Whether it works with this site's contact model.</param>
internal sealed record AssistantComponent(
    string Identifier,
    string Kind,
    string Name,
    string? Description,
    IReadOnlyList<string>? Views,
    IReadOnlyList<AssistantMeasure>? Measures,
    IReadOnlyList<AssistantField>? Fields,
    bool HasSettings,
    IReadOnlyList<AssistantFilter> Filters,
    int DefaultWidth,
    int DefaultHeight,
    int MinWidth,
    int MinHeight,
    string Availability,
    bool AvailableOnThisSite);

/// <summary>A value a data source can show.</summary>
/// <param name="Identifier">The identifier views name it by.</param>
/// <param name="Name">The name shown to admin users.</param>
/// <param name="Format">How it shows, with the currency code of an amount.</param>
/// <param name="Additive">Whether its values can be added up across groups.</param>
internal sealed record AssistantMeasure(string Identifier, string Name, string Format, bool Additive);

/// <summary>A field a data source can group by.</summary>
/// <param name="Identifier">The identifier views name it by.</param>
/// <param name="Name">The name shown to admin users.</param>
/// <param name="Type">"time" for the date the range filters on, "additionalTime" for one a view can pick instead, otherwise the kind of its values.</param>
internal sealed record AssistantField(string Identifier, string Name, string Type);

/// <summary>A filter a data source or widget reads.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="Name">The label of its choices.</param>
internal sealed record AssistantFilter(string Identifier, string Name);

/// <summary>One setting of a data source or widget.</summary>
/// <param name="Name">The name of the setting in a tile's settings.</param>
/// <param name="Label">The label in the tile's properties; null when the setting has no form field.</param>
/// <param name="Explanation">The explanation in the tile's properties, or null.</param>
/// <param name="Type">The .NET type of its value.</param>
/// <param name="Schema">The JSON schema of its value.</param>
/// <param name="DefaultValue">The value it has when left out.</param>
/// <param name="Required">Whether a value is required.</param>
/// <param name="Choices">The allowed values, when they can be listed.</param>
/// <param name="ChoicesNote">Why the choices are missing or incomplete; null when they are complete or the value is free.</param>
/// <param name="PickedFromSite">Whether the value is picked from what the site holds, or may be; not part of the description an assistant gets.</param>
internal sealed record AssistantSetting(
    string Name,
    string? Label,
    string? Explanation,
    string Type,
    JsonNode Schema,
    JsonElement DefaultValue,
    bool Required,
    IReadOnlyList<AssistantChoice>? Choices,
    string? ChoicesNote,
    [property: JsonIgnore] bool PickedFromSite);

/// <summary>One allowed value of a setting.</summary>
/// <param name="Value">The value as a tile's settings store it.</param>
/// <param name="Text">The text shown to admin users.</param>
internal sealed record AssistantChoice(JsonElement Value, string? Text);

/// <summary>A dashboard in a list.</summary>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
/// <param name="TileCount">The number of tiles.</param>
internal sealed record AssistantDashboardSummary(string CodeName, string DisplayName, int TileCount);

/// <summary>What saving a dashboard did.</summary>
/// <param name="Status">"created", "replaced", or "refused" when nothing was written.</param>
/// <param name="CodeName">The dashboard's code name.</param>
/// <param name="Problems">Every reason for a refusal; null when the dashboard was saved.</param>
internal sealed record AssistantSaveResult(string Status, string CodeName, IReadOnlyList<string>? Problems);

/// <summary>A dashboard as C#.</summary>
/// <param name="Code">A C# file with a class that defines the dashboard.</param>
/// <param name="Problems">What stops the code from repeating the dashboard; null when nothing does.</param>
internal sealed record AssistantCode(string Code, IReadOnlyList<string>? Problems);

/// <summary>The states of a dashboard's tiles after loading each.</summary>
/// <param name="From">First day of the loaded range, in the server's time zone.</param>
/// <param name="To">Last day of the loaded range.</param>
/// <param name="Tiles">The tiles in reading order.</param>
internal sealed record AssistantCheckResult(DateOnly From, DateOnly To, IReadOnlyList<AssistantTileState> Tiles);

/// <summary>What one tile shows after loading, without any of its data.</summary>
/// <param name="Title">The tile's title.</param>
/// <param name="Component">The identifier of its data source or widget.</param>
/// <param name="State">The state.</param>
/// <param name="Message">One of the library's own messages; null when data loaded.</param>
/// <param name="Shape">The shape of the result; null when nothing loaded.</param>
/// <param name="Count">The number of points or rows; null when nothing loaded.</param>
internal sealed record AssistantTileState(string Title, string Component, string State, string? Message, string? Shape, int? Count);
