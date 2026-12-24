using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Assistant;

/// <summary>
/// Writes one dashboard as the C# file that defines it. Values are written as literals; one without a literal is written as the JSON it is
/// read from, so that nothing is lost.
/// </summary>
internal sealed class DashboardCode
{
    /// <summary>The C# keywords of the built-in types, which the code writes in place of their type names.</summary>
    private static readonly Dictionary<Type, string> keywords = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(sbyte)] = "sbyte",
        [typeof(char)] = "char",
        [typeof(short)] = "short",
        [typeof(ushort)] = "ushort",
        [typeof(int)] = "int",
        [typeof(uint)] = "uint",
        [typeof(long)] = "long",
        [typeof(ulong)] = "ulong",
        [typeof(float)] = "float",
        [typeof(double)] = "double",
        [typeof(decimal)] = "decimal",
        [typeof(string)] = "string",
        [typeof(object)] = "object",
    };

    /// <summary>The collection types a C# collection expression can create, besides arrays.</summary>
    private static readonly HashSet<Type> collectionTypes =
        [typeof(IEnumerable<>), typeof(ICollection<>), typeof(IList<>), typeof(IReadOnlyCollection<>), typeof(IReadOnlyList<>), typeof(List<>), typeof(HashSet<>)];

    /// <summary>The comment above filter values that may be IDs.</summary>
    private const string IdNote = "// The values may be IDs in the database this code came from. Look them up on the site instead.";

    /// <summary>The namespaces the file imports.</summary>
    private readonly HashSet<string> namespaces = [typeof(DashboardDefinition).Namespace!];

    /// <summary>The types written by their short name.</summary>
    private readonly Dictionary<string, Type> shortNames = [];

    /// <summary>Creates the writer; only <see cref="Write"/> uses it, once.</summary>
    private DashboardCode()
    {
    }

    /// <summary>Writes a dashboard as a C# file with one class, whose <c>Create</c> method gives the definition.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="findSchema">Gives the description of a tile's data source, by its identifier; null for a widget or an unknown one.</param>
    /// <param name="findNote">Gives a comment, on one line, to put above a setting's value, or null; takes the settings class, the setting's JSON name and its value.</param>
    /// <returns>The file's text, with <c>\n</c> line endings.</returns>
    public static string Write(DashboardDefinition dashboard, Func<string, ReportSourceSchema?> findSchema, Func<Type, string, object?, string?> findNote)
    {
        var code = new DashboardCode();
        var body = new StringBuilder();
        body.Append(CultureInfo.InvariantCulture, $$"""
            /// <summary>Defines the dashboard <c>{{dashboard.CodeName}}</c>.</summary>
            public static class {{ClassName(dashboard.CodeName)}}
            {
                /// <summary>Gives the definition, to create the dashboard with <see cref="DashboardProvisioner.Ensure"/>.</summary>
                /// <returns>The definition.</returns>
                public static DashboardDefinition Create() =>
                    new({{Text(dashboard.CodeName)}}, {{Text(dashboard.DisplayName)}},
                    [

            """);
        foreach (var tile in dashboard.Tiles)
        {
            code.WriteTile(body, tile, findSchema(tile.ComponentIdentifier), findNote);
        }

        body.Append("        ])");
        var members = new List<string>();
        if (dashboard.DefaultRangeDays != DashboardInfo.DefaultRangeDays)
        {
            members.Add($"DefaultRangeDays = {dashboard.DefaultRangeDays}");
        }

        if (!string.IsNullOrEmpty(dashboard.Workspace))
        {
            members.Add($"Workspace = {Text(dashboard.Workspace)}");
        }

        if (dashboard.Filters.Count > 0)
        {
            members.Add($"Filters = [{string.Join(", ", dashboard.Filters.Select(Text))}]");
        }

        if (dashboard.FilterValues.Count > 0)
        {
            string note = dashboard.FilterValues.Values.Any(MayBeIds) ? $"{IdNote}\n            " : string.Empty;
            members.Add($"{note}FilterValues = new {code.Name(typeof(Dictionary<string, IReadOnlyList<string>>))} {{ {string.Join(", ", dashboard.FilterValues.Select(item => $"[{Text(item.Key)}] = [{string.Join(", ", item.Value.Select(Text))}]"))} }}");
        }

        if (!dashboard.FilterByAnyItem)
        {
            members.Add("FilterByAnyItem = false");
        }

        if (dashboard.IsRestricted)
        {
            members.Add("IsRestricted = true");
        }

        if (members.Count > 0)
        {
            body.Append(CultureInfo.InvariantCulture, $"\n        {{\n{string.Concat(members.Select(member => $"            {member},\n"))}        }}");
        }

        body.Append(";\n}\n");
        var usings = code.namespaces.Order(StringComparer.Ordinal).GroupBy(name => name.Split('.')[0]).OrderBy(group => group.Key != "System");
        return $"{string.Join('\n', usings.Select(group => string.Concat(group.Select(name => $"using {name};\n"))))}\n{body}".ReplaceLineEndings("\n");
    }

    /// <summary>Appends a tile of the definition.</summary>
    /// <param name="body">Receives the lines.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="schema">The description of its data source; null for a widget.</param>
    /// <param name="findNote">Gives the comment above a setting's value, or null.</param>
    private void WriteTile(StringBuilder body, TileDefinition tile, ReportSourceSchema? schema, Func<Type, string, object?, string?> findNote)
    {
        const string Indent = "            ";
        body.Append(CultureInfo.InvariantCulture,
            $"{Indent}new({Text(tile.ComponentIdentifier)}, {Text(tile.Title)}, {tile.X}, {tile.Y}, {tile.Width}, {tile.Height})");
        if (tile.Description is null && tile.View is null && tile.Properties is null && tile.ExtenderProperties.Count == 0 && tile.Filters.Count == 0)
        {
            body.Append(",\n");
            return;
        }

        body.Append(CultureInfo.InvariantCulture, $"\n{Indent}{{\n");
        if (tile.Description is { } description)
        {
            body.Append(CultureInfo.InvariantCulture, $"{Indent}    Description = {Text(description)},\n");
        }

        if (tile.View is { } view)
        {
            body.Append(CultureInfo.InvariantCulture, $"{Indent}    View = {View(view.View, schema)},\n");
        }

        if (tile.Properties is { } properties)
        {
            WriteProperties(body, properties, $"{Indent}    ", $"{nameof(TileDefinition.Properties)} = ", findNote);
        }

        if (tile.ExtenderProperties.Count > 0)
        {
            body.Append(CultureInfo.InvariantCulture, $"{Indent}    ExtenderProperties =\n{Indent}    [\n");
            foreach (object extenderProperties in tile.ExtenderProperties)
            {
                WriteProperties(body, extenderProperties, $"{Indent}        ", string.Empty, findNote);
            }

            body.Append(CultureInfo.InvariantCulture, $"{Indent}    ],\n");
        }

        if (tile.Filters.Count > 0)
        {
            WriteFilters(body, tile.Filters, $"{Indent}    ");
        }

        body.Append(CultureInfo.InvariantCulture, $"{Indent}}},\n");
    }

    /// <summary>Tells whether filter values may be IDs, which differ between databases.</summary>
    /// <param name="values">The values.</param>
    /// <returns>True when one is a whole number.</returns>
    private static bool MayBeIds(IReadOnlyList<string> values) => values.Any(value => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _));

    /// <summary>Appends what a tile does with dashboard filters, one per line.</summary>
    /// <param name="body">Receives the lines.</param>
    /// <param name="filters">The rules by filter identifier.</param>
    /// <param name="indent">The indentation of the first line.</param>
    private void WriteFilters(StringBuilder body, IReadOnlyDictionary<string, TileFilter> filters, string indent)
    {
        body.Append(CultureInfo.InvariantCulture, $"{indent}Filters = new {Name(typeof(Dictionary<string, TileFilter>))}\n{indent}{{\n");
        foreach (var (identifier, filter) in filters)
        {
            bool isFixed = filter.Rule.Mode == TileFilterMode.Fixed;
            if (isFixed && MayBeIds(filter.Rule.Values))
            {
                body.Append(CultureInfo.InvariantCulture, $"{indent}    {IdNote}\n");
            }

            string rule = isFixed ? $"{nameof(TileFilter.Fixed)}({string.Join(", ", filter.Rule.Values.Select(Text))})" : nameof(TileFilter.Ignored);
            body.Append(CultureInfo.InvariantCulture, $"{indent}    [{Text(identifier)}] = {Name(typeof(TileFilter))}.{rule},\n");
        }

        body.Append(CultureInfo.InvariantCulture, $"{indent}}},\n");
    }

    /// <summary>Appends a tile's settings, one per line.</summary>
    /// <param name="body">Receives the lines.</param>
    /// <param name="properties">The settings.</param>
    /// <param name="indent">The indentation of the first line.</param>
    /// <param name="assigned">What comes before the settings on the first line, such as the property they are assigned to.</param>
    /// <param name="findNote">Gives the comment above a setting's value, or null.</param>
    private void WriteProperties(StringBuilder body, object properties, string indent, string assigned, Func<Type, string, object?, string?> findNote)
    {
        var type = properties.GetType();
        if (ChangedMembers(properties) is not { } members)
        {
            body.Append(CultureInfo.InvariantCulture, $"{indent}{assigned}{Json(properties, type)},\n");
            return;
        }

        if (members.Count == 0)
        {
            body.Append(CultureInfo.InvariantCulture, $"{indent}{assigned}new {Name(type)}(),\n");
            return;
        }

        body.Append(CultureInfo.InvariantCulture, $"{indent}{assigned}new {Name(type)}\n{indent}{{\n");
        foreach (var (field, member) in members)
        {
            object? value = field.Get!(properties);
            if (findNote(type, field.Name, value) is { } note)
            {
                body.Append(CultureInfo.InvariantCulture, $"{indent}    // {note}\n");
            }

            body.Append(CultureInfo.InvariantCulture, $"{indent}    {Identifier(member)} = {Value(value, field.PropertyType)},\n");
        }

        body.Append(CultureInfo.InvariantCulture, $"{indent}}},\n");
    }

    /// <summary>Writes a view as the <see cref="ReportView"/> call that creates it, without arguments that have their default.</summary>
    /// <param name="view">A view that fits its data source.</param>
    /// <param name="schema">The data source's description.</param>
    /// <returns>The expression.</returns>
    private static string View(TileView view, ReportSourceSchema? schema)
    {
        static string List(IEnumerable<string> identifiers) => $"[{string.Join(", ", identifiers.Select(Text))}]";
        static string? Optional(bool isDefault, string argument) => isDefault ? null : argument;

        schema = schema?.ForDate(view.Date);
        string? grain = Optional(view.Grain == ReportGrain.Day, $"grain: {nameof(ReportGrain)}.{view.Grain}");

        // Only a grouping by the date has buckets; a tile can still hold a grain from an earlier view.
        string? groupGrain = view.GroupBy.Contains(schema?.TimeDimension?.Identifier ?? string.Empty, StringComparer.OrdinalIgnoreCase) ? grain : null;
        string? TopN(int normal) => Optional(view.TopN == normal, $"topN: {view.TopN.ToString(CultureInfo.InvariantCulture)}");
        string? sortBy = Optional(view.SortBy is null, $"sortBy: {Text(view.SortBy ?? string.Empty)}");
        string? ascending = Optional(view.SortDescending, "sortDescending: false");
        string?[] arguments = view.Kind switch
        {
            ReportViewKind.Number => [Text(view.Measures[0]), view.Compare switch
            {
                ReportComparison.PreviousPeriod => "compare: true",
                ReportComparison.LastYear => $"{nameof(ReportComparison)}.{nameof(ReportComparison.LastYear)}",
                ReportComparison.Target => $"{nameof(ReportComparison)}.{nameof(ReportComparison.Target)}, target: {view.Target?.ToString(CultureInfo.InvariantCulture)}M",
                ReportComparison.None or _ => null,
            }],
            ReportViewKind.Line when view.SplitBy is { } splitBy => [Text(view.Measures[0]), $"splitBy: {Text(splitBy)}", grain],
            ReportViewKind.Line => [List(view.Measures), grain],
            ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut =>
                [Text(view.GroupBy[0]), Text(view.Measures[0]), TopN(10), Optional(!view.Other, "other: true"), groupGrain,
                    Optional(view.SplitBy is null || view.Kind == ReportViewKind.Donut, $"splitBy: {Text(view.SplitBy ?? string.Empty)}"),
                    Optional(view.SplitBy is null || view.Kind == ReportViewKind.Donut || view.Arrangement == ReportArrangement.Clustered, $"arrangement: {nameof(ReportArrangement)}.{view.Arrangement}")],
            ReportViewKind.Map => [Text(view.GroupBy[0]), Text(view.Measures[0])],
            ReportViewKind.Table => [List(view.GroupBy), List(view.Measures), sortBy, ascending, TopN(10), groupGrain],
            ReportViewKind.Rows => [sortBy, ascending, TopN(50)],
            _ => throw new InvalidOperationException($"The view {view.Kind} can't be written as code."),
        };
        string date = view.Date switch
        {
            null => string.Empty,
            ReportContext.AllDates => $".{nameof(ReportView.ForAllDates)}()",
            var picked => $".{nameof(ReportView.ByDate)}({Text(picked)})",
        };
        return $"{nameof(ReportView)}.{view.Kind}({string.Join(", ", arguments.Where(argument => argument is not null))}){date}";
    }

    /// <summary>Writes a value as an expression that can be assigned to its declared type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="declared">The declared type of the property or item that holds it.</param>
    /// <returns>The expression.</returns>
    private string Value(object? value, Type declared)
    {
        switch (value)
        {
            case null:
                return "null";
            case string text:
                return Text(text);
            case bool flag:
                return flag ? "true" : "false";
            case sbyte or byte or short or ushort or int or uint or long or ulong:
                return ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
            case decimal number:
                return $"{number.ToString(CultureInfo.InvariantCulture)}M";
            case double number when double.IsFinite(number):
                return $"{number.ToString("R", CultureInfo.InvariantCulture)}D";
            case Guid guid:
                return $"{Name(typeof(Guid))}.{nameof(Guid.Parse)}(\"{guid}\")";
            case Enum when Enum.IsDefined(value.GetType(), value):
                return $"{Name(value.GetType())}.{Identifier(value.ToString()!)}";
            default:
                break;
        }

        var type = value.GetType();
        if (value is IEnumerable items && ItemType(declared) is { } itemType)
        {
            return $"[{string.Join(", ", items.Cast<object?>().Select(item => Value(item, itemType)))}]";
        }

        return type == declared && ChangedMembers(value) is { } members
            ? members.Count == 0
                ? $"new {Name(type)}()"
                : $"new {Name(type)} {{ {string.Join(", ", members.Select(member => $"{Identifier(member.Member)} = {Value(member.Field.Get!(value), member.Field.PropertyType)}"))} }}"
            : Json(value, declared);
    }

    /// <summary>Gives the type of a collection's items.</summary>
    /// <param name="declared">The collection's declared type.</param>
    /// <returns>The items' type; null when a collection expression can't create the declared type.</returns>
    private static Type? ItemType(Type declared) =>
        declared.IsSZArray ? declared.GetElementType()
        : declared.IsGenericType && collectionTypes.Contains(declared.GetGenericTypeDefinition()) ? declared.GetGenericArguments()[0]
        : null;

    /// <summary>Lists the members an object initializer must set to repeat an object.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The required members and those that differ from a new instance; null when an object initializer can't repeat the object.</returns>
    private static List<(JsonPropertyInfo Field, string Member)>? ChangedMembers(object value)
    {
        var type = value.GetType();
        if (!TileSettingsJson.IsObject(type) || !(type.IsValueType || type.GetConstructor(Type.EmptyTypes) is not null))
        {
            return null;
        }

        object defaults = Activator.CreateInstance(type)!;
        var members = new List<(JsonPropertyInfo Field, string Member)>();
        foreach (var field in TileSettingsJson.Fields(type))
        {
            string Stored(object owner) => TileSettingsJson.ToElement(field.Get!(owner), field.PropertyType).GetRawText();
            if (!field.IsRequired && Stored(value) == Stored(defaults))
            {
                continue;
            }

            if (field.AttributeProvider is not PropertyInfo { SetMethod.IsPublic: true } property)
            {
                return null;
            }

            members.Add((field, property.Name));
        }

        return members;
    }

    /// <summary>Writes a value as the call that reads it from JSON, by the rules a tile's settings are read by.</summary>
    /// <param name="value">The value.</param>
    /// <param name="declared">Its declared type.</param>
    /// <returns>The expression.</returns>
    private string Json(object value, Type declared) =>
        $"{Name(typeof(JsonSerializer))}.{nameof(JsonSerializer.Deserialize)}<{Name(declared)}>({Text(TileSettingsJson.ToElement(value, declared).GetRawText())}, {Name(typeof(JsonSerializerOptions))}.{nameof(JsonSerializerOptions.Web)})";

    /// <summary>Gives the name to write for a type, and imports its namespace. A second type of the same name is written in full.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private string Name(Type type)
    {
        if (keywords.TryGetValue(type, out string? keyword))
        {
            return keyword;
        }

        if (type.IsSZArray)
        {
            return $"{Name(type.GetElementType()!)}[]";
        }

        string name = Identifier(type.Name.Split('`')[0]);
        if (type.DeclaringType is { } outer)
        {
            name = $"{Name(outer)}.{name}";
        }
        else if (!string.IsNullOrEmpty(type.Namespace))
        {
            var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            if (shortNames.TryAdd(name, definition) || shortNames[name] == definition)
            {
                namespaces.Add(type.Namespace);
            }
            else
            {
                name = $"global::{type.Namespace}.{name}";
            }
        }

        return type.IsGenericType ? $"{name}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>" : name;
    }

    /// <summary>Makes a member or type name usable where it is also a C# keyword.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name with an at sign when it starts with a lowercase letter, as every keyword does.</returns>
    private static string Identifier(string name) => char.IsLower(name[0]) ? $"@{name}" : name;

    /// <summary>Gives the class name for a dashboard.</summary>
    /// <param name="codeName">The code name.</param>
    /// <returns>The code name's letters and digits, starting with a letter and ending in "Dashboard".</returns>
    private static string ClassName(string codeName)
    {
        string name = string.Concat(codeName.Split('.', '-', '_').Where(part => part.Length > 0).Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
        name = string.Concat(name.Where(char.IsLetterOrDigit));
        name = name.Length > 0 && char.IsLetter(name[0]) ? name : $"Dashboard{name}";
        return name.EndsWith("Dashboard", StringComparison.Ordinal) ? name : $"{name}Dashboard";
    }

    /// <summary>Writes a text as a C# string literal on one line; characters that can't be seen are escaped.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The literal, with its quotes.</returns>
    internal static string Text(string text)
    {
        var literal = new StringBuilder("\"");
        for (int index = 0; index < text.Length; index++)
        {
            char character = text[index];
            if (character is '"' or '\\')
            {
                literal.Append('\\').Append(character);
            }
            else if (char.IsSurrogatePair(text, index))
            {
                literal.Append(character).Append(text[++index]);
            }
            else if (char.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
            {
                literal.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
            }
            else
            {
                literal.Append(character);
            }
        }

        return literal.Append('"').ToString();
    }
}
