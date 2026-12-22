using System.Reflection;
using System.Runtime.CompilerServices;

using CMS;
using CMS.Helpers;

using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Registration;

/// <summary>The registered data sources, widgets and filters, read once from the assembly attributes of discoverable assemblies.</summary>
internal sealed class ReportRegistry
{
    private readonly Dictionary<string, ReportComponentRegistration> components = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ReportFilterRegistration> filters = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Reads and validates the registrations of the assemblies marked <see cref="AssemblyDiscoverableAttribute"/>; other assemblies are ignored.
    /// Runs every data source's <see cref="ReportDataSource.Describe"/> once.
    /// </summary>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <exception cref="InvalidOperationException">When any registration or description is invalid; the message lists every problem.</exception>
    public ReportRegistry(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        // Kentico reads registrations only from discoverable assemblies; an unmarked assembly's attributes don't count here either.
        var discoverable = assemblies.Distinct().Where(assembly => assembly.IsDefined(typeof(AssemblyDiscoverableAttribute))).ToList();
        var errors = new List<string>();

        // Filters first, so data sources and widgets can be checked against them.
        foreach (var attribute in discoverable.SelectMany(Read<IReportFilterAttribute>))
        {
            int problems = errors.Count;
            CheckCommon(attribute.Identifier, attribute.DisplayName, attribute.FilterType, "filter", errors);
            var current = filters.GetValueOrDefault(attribute.Identifier);

            // A class derived from the filter already there replaces it, whichever comes first, so a site can limit a filter of the library.
            if (errors.Count > problems || current?.FilterType.IsSubclassOf(attribute.FilterType) == true)
            {
                continue;
            }

            if (current is null || attribute.FilterType.IsSubclassOf(current.FilterType))
            {
                filters[attribute.Identifier] = new(attribute.Identifier, attribute.DisplayName, attribute.FilterType);
            }
            else
            {
                errors.Add($"{attribute.Identifier}: the filter identifier is registered more than once.");
            }
        }

        // Data sources and widgets share one set of identifiers, so a tile's identifier names exactly one of them.
        foreach (var attribute in discoverable.SelectMany(Read<RegisterReportComponentAttribute>))
        {
            if (Register(attribute, errors) is { } registration && !components.TryAdd(attribute.Identifier, registration))
            {
                errors.Add($"{attribute.Identifier}: the identifier is registered more than once.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Report data source, widget and filter registrations are not valid:{Environment.NewLine}- {string.Join($"{Environment.NewLine}- ", errors)}");
        }
    }

    /// <summary>Gets the registered data sources and widgets.</summary>
    public IReadOnlyCollection<ReportComponentRegistration> Components => components.Values;

    /// <summary>Gets the registered filters.</summary>
    public IReadOnlyCollection<ReportFilterRegistration> Filters => filters.Values;

    /// <summary>Finds a data source or widget by identifier, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example one a tile stores.</param>
    /// <returns>The registration, or null when nothing is registered under it.</returns>
    public ReportComponentRegistration? FindComponent(string identifier) => components.GetValueOrDefault(identifier);

    /// <summary>Finds the data source or widget of a stored tile.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The registration; null when nothing is registered under the tile's identifier, or something of another kind.</returns>
    public ReportComponentRegistration? FindFor(StoredTile tile) =>
        FindComponent(tile.ComponentIdentifier) is { } component && component.Kind == tile.Kind ? component : null;

    /// <summary>Finds a filter by identifier, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example one a view stores.</param>
    /// <returns>The registration, or null when no filter is registered under it.</returns>
    public ReportFilterRegistration? FindFilter(string identifier) => filters.GetValueOrDefault(identifier);

    /// <summary>
    /// Lists the filters a data source or widget class reads. For a class registered more than once, those of all its registrations, because a
    /// settings form knows only the class.
    /// </summary>
    /// <param name="componentType">The class.</param>
    /// <returns>The filters, each once; none for a class that isn't registered.</returns>
    public IEnumerable<ReportFilterRegistration> FiltersOf(Type componentType) =>
        components.Values.Where(component => component.ComponentType == componentType).SelectMany(component => component.Filters).Distinct();

    /// <summary>Lists what the picker offers: data sources and widgets that work with the site's contact model and whose permission the user has.</summary>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <param name="hasPermission">Tells whether the current user has a permission of the dashboards application.</param>
    /// <returns>The usable registrations.</returns>
    public async Task<IReadOnlyList<ReportComponentRegistration>> ListUsable(bool customerDataPlatform, Func<string, Task<bool>> hasPermission)
    {
        ArgumentNullException.ThrowIfNull(hasPermission);
        var usable = new List<ReportComponentRegistration>();
        foreach (var component in components.Values)
        {
            if (await component.IsUsable(customerDataPlatform, hasPermission))
            {
                usable.Add(component);
            }
        }

        return usable;
    }

    /// <summary>Checks one data source or widget registration, and describes a data source.</summary>
    /// <param name="attribute">The registration.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <returns>The registration, or null when it has a problem.</returns>
    private ReportComponentRegistration? Register(RegisterReportComponentAttribute attribute, List<string> errors)
    {
        int problems = errors.Count;
        string kind = attribute.Kind == ReportComponentKind.DataSource ? "data source" : "widget";
        CheckCommon(attribute.Identifier, attribute.DisplayName, attribute.ComponentType, kind, errors);
        if (string.IsNullOrWhiteSpace(attribute.Permission))
        {
            errors.Add($"{attribute.Identifier}: the permission is empty.");
        }

        if (attribute.CacheMinutes < 0)
        {
            errors.Add($"{attribute.Identifier}: CacheMinutes is negative; use 0 to turn caching off.");
        }

        if (!Enum.IsDefined(attribute.Availability))
        {
            errors.Add($"{attribute.Identifier}: Availability is not a defined value.");
        }

        CheckSize(attribute, errors);

        var declared = new List<ReportFilterRegistration>();
        foreach (string? identifier in (attribute.Filters ?? []).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (filters.TryGetValue(identifier ?? string.Empty, out var filter))
            {
                declared.Add(filter);
            }
            else
            {
                errors.Add($"{attribute.Identifier}: the filter '{identifier}' is not registered.");
            }
        }

        if (errors.Count > problems)
        {
            return null;
        }

        bool hasOwnConditions = true;
        var schema = attribute.Kind == ReportComponentKind.DataSource ? Describe(attribute, errors, out hasOwnConditions) : null;
        foreach (var field in schema?.Fields.Where(field => field.Filter is not null && !declared.Exists(filter => string.Equals(filter.Identifier, field.Filter, StringComparison.OrdinalIgnoreCase))) ?? [])
        {
            errors.Add($"{attribute.Identifier}: the dimension '{field.Identifier}' links to the filter '{field.Filter}', which the data source doesn't read.");
        }

        foreach (var (filter, _) in schema?.FilterColumns.Where(column => !declared.Exists(filter => string.Equals(filter.Identifier, column.Filter, StringComparison.OrdinalIgnoreCase))) ?? [])
        {
            errors.Add($"{attribute.Identifier}: FilterBy names the filter '{filter}', which isn't in the registration's Filters.");
        }

        // Its tiles would look filtered and show everything.
        foreach (var filter in schema is null || hasOwnConditions ? [] : declared.Where(filter => !schema.FilterColumns.Any(column => string.Equals(filter.Identifier, column.Filter, StringComparison.OrdinalIgnoreCase))))
        {
            errors.Add($"{attribute.Identifier}: the registration names the filter '{filter.Identifier}', but nothing applies it; add FilterBy, or override Where.");
        }

        return errors.Count > problems
            ? null
            : new ReportComponentRegistration(attribute.Kind, attribute.Identifier, attribute.DisplayName, attribute.CustomerDataPlatformDisplayName,
                attribute.Description, attribute.IconName, attribute.Permission, declared, attribute.CacheMinutes, attribute.MinWidth, attribute.MinHeight,
                attribute.DefaultWidth, attribute.DefaultHeight, attribute.Availability, attribute.AllowAssistant, attribute.ComponentType, FindSettingsType(attribute.ComponentType), schema);
    }

    /// <summary>Runs a data source's description and checks it.</summary>
    /// <param name="attribute">The data source's registration; its type is concrete.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <param name="hasOwnConditions">Whether the source's own code may apply filters.</param>
    /// <returns>The description; usable only when no problem was added.</returns>
    private static ReportSourceSchema? Describe(RegisterReportComponentAttribute attribute, List<string> errors, out bool hasOwnConditions)
    {
        // Describe declares fields only, so it runs once here on an instance without its injected services, before any container exists.
        var source = (ReportDataSource)RuntimeHelpers.GetUninitializedObject(attribute.ComponentType);
        hasOwnConditions = source.HasOwnConditions;
        var builder = new ReportDataSourceBuilder();
        try
        {
            source.Describe(builder);
        }
        catch (Exception exception)
        {
            errors.Add($"{attribute.Identifier}: Describe threw {exception.GetType().Name}: {exception.Message}");
            return null;
        }

        var problems = new List<string>();
        var schema = builder.Build(problems);
        errors.AddRange(problems.Select(problem => $"{attribute.Identifier}: {problem}"));
        return schema;
    }

    /// <summary>Reads an assembly's registrations of one kind, without creating its other attributes.</summary>
    /// <typeparam name="T">The attribute type or interface the registry reads.</typeparam>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The attributes.</returns>
    private static IEnumerable<T> Read<T>(Assembly assembly) =>

        // Only this library's attributes are created: some of Kentico's resolve services in their constructors, which fails before Kentico starts.
        assembly.GetCustomAttributesData()
            .Select(data => data.AttributeType)
            .Where(type => typeof(T).IsAssignableFrom(type))
            .Distinct()
            .SelectMany(type => assembly.GetCustomAttributes(type))
            .OfType<T>();

    /// <summary>Checks what all registrations share: a code name identifier, a display name and a concrete type.</summary>
    /// <param name="identifier">The registered identifier.</param>
    /// <param name="displayName">The registered display name.</param>
    /// <param name="type">The registered type.</param>
    /// <param name="kind">"data source", "widget" or "filter", for the messages.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    private static void CheckCommon(string identifier, string displayName, Type type, string kind, List<string> errors)
    {
        if (!ValidationHelper.IsCodeName(identifier, false))
        {
            errors.Add($"'{identifier}' ({type.FullName}): the {kind} identifier is not a valid code name.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            errors.Add($"{identifier}: the {kind} display name is empty.");
        }

        // The attribute's type constraint guarantees the base class; dependency injection still can't create an abstract or open generic type.
        if (type.IsAbstract || type.ContainsGenericParameters)
        {
            errors.Add($"{identifier}: {type.FullName} is not a concrete {kind} class.");
        }
    }

    /// <summary>Checks the minimum and default tile sizes against each other and the grid.</summary>
    /// <param name="attribute">The registration.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    private static void CheckSize(RegisterReportComponentAttribute attribute, List<string> errors)
    {
        if (attribute.MinWidth < 1 || attribute.MinHeight < 1)
        {
            errors.Add($"{attribute.Identifier}: MinWidth and MinHeight must be at least 1.");
        }

        if (attribute.DefaultWidth < attribute.MinWidth || attribute.DefaultHeight < attribute.MinHeight)
        {
            errors.Add($"{attribute.Identifier}: DefaultWidth and DefaultHeight must not be below MinWidth and MinHeight.");
        }

        if (attribute.DefaultWidth > TileLayoutRules.Columns || attribute.DefaultHeight > TileLayoutRules.MaxHeight)
        {
            errors.Add($"{attribute.Identifier}: a tile is at most {TileLayoutRules.Columns} columns wide and {TileLayoutRules.MaxHeight} rows high.");
        }
    }

    /// <summary>Finds the settings type of a data source or the properties type of a widget.</summary>
    /// <param name="componentType">The registered type.</param>
    /// <returns>The type argument of the <see cref="ReportDataSource{TSettings}"/> or <see cref="ReportWidget{TProperties}"/> it derives from, or null when it has none.</returns>
    private static Type? FindSettingsType(Type componentType)
    {
        for (var type = componentType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(ReportWidget<>) || type.GetGenericTypeDefinition() == typeof(ReportDataSource<>)))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
