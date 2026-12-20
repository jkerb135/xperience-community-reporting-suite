using System.Reflection;

using CMS;
using CMS.Helpers;

using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Registration;

/// <summary>The registered report widgets and filters, read once from the assembly attributes of discoverable assemblies.</summary>
internal sealed class ReportRegistry
{
    private readonly Dictionary<string, ReportWidgetRegistration> widgets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ReportFilterRegistration> filters = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads and validates the registrations of the assemblies marked <see cref="AssemblyDiscoverableAttribute"/>; other assemblies are ignored.</summary>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <exception cref="InvalidOperationException">When any registration is invalid; the message lists every problem.</exception>
    public ReportRegistry(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        // Kentico reads registrations only from discoverable assemblies; an unmarked assembly's attributes don't count here either.
        var discoverable = assemblies.Distinct().Where(assembly => assembly.IsDefined(typeof(AssemblyDiscoverableAttribute))).ToList();
        var errors = new List<string>();

        // Filters first, so widgets can be checked against them.
        foreach (var attribute in discoverable.SelectMany(assembly => Read<IReportFilterAttribute>(assembly, typeof(RegisterReportFilterAttribute<>))))
        {
            var problems = errors.Count;
            CheckCommon(attribute.Identifier, attribute.DisplayName, attribute.FilterType, "filter", errors);
            if (errors.Count == problems && !filters.TryAdd(attribute.Identifier, new(attribute.Identifier, attribute.DisplayName, attribute.FilterType)))
            {
                errors.Add($"{attribute.Identifier}: the filter identifier is registered more than once.");
            }
        }

        foreach (var attribute in discoverable.SelectMany(assembly => Read<IReportWidgetAttribute>(assembly, typeof(RegisterReportWidgetAttribute<>))))
        {
            var problems = errors.Count;
            CheckCommon(attribute.Identifier, attribute.DisplayName, attribute.WidgetType, "widget", errors);
            if (string.IsNullOrWhiteSpace(attribute.Permission))
            {
                errors.Add($"{attribute.Identifier}: the permission is empty.");
            }

            if (attribute.CacheMinutes < 0)
            {
                errors.Add($"{attribute.Identifier}: CacheMinutes is negative; use 0 to turn caching off.");
            }

            CheckSize(attribute, errors);

            var declared = new List<ReportFilterRegistration>();
            foreach (var identifier in (attribute.Filters ?? []).Distinct(StringComparer.OrdinalIgnoreCase))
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
                continue;
            }

            var registration = new ReportWidgetRegistration(attribute.Identifier, attribute.DisplayName, attribute.Description, attribute.IconName,
                attribute.Permission, declared, attribute.CacheMinutes, attribute.MinWidth, attribute.MinHeight, attribute.DefaultWidth,
                attribute.DefaultHeight, attribute.WidgetType, FindPropertiesType(attribute.WidgetType));
            if (!widgets.TryAdd(attribute.Identifier, registration))
            {
                errors.Add($"{attribute.Identifier}: the widget identifier is registered more than once.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Report widget and filter registrations are not valid:{Environment.NewLine}- {string.Join($"{Environment.NewLine}- ", errors)}");
        }
    }

    /// <summary>Gets the registered widgets.</summary>
    public IReadOnlyCollection<ReportWidgetRegistration> Widgets => widgets.Values;

    /// <summary>Gets the registered filters.</summary>
    public IReadOnlyCollection<ReportFilterRegistration> Filters => filters.Values;

    /// <summary>Finds a widget by identifier, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example one a tile stores.</param>
    /// <returns>The registration, or null when no widget is registered under it.</returns>
    public ReportWidgetRegistration? FindWidget(string identifier) => widgets.GetValueOrDefault(identifier);

    /// <summary>Reads an assembly's registrations of one generic attribute, without creating its other attributes.</summary>
    /// <typeparam name="T">The view of the attribute the registry reads.</typeparam>
    /// <param name="assembly">The assembly.</param>
    /// <param name="definition">The open generic attribute type.</param>
    /// <returns>The attributes.</returns>
    private static IEnumerable<T> Read<T>(Assembly assembly, Type definition) =>

        // Only this library's attributes are created: some of Kentico's resolve services in their constructors, which fails before Kentico starts.
        assembly.GetCustomAttributesData()
            .Select(data => data.AttributeType)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == definition)
            .Distinct()
            .SelectMany(type => assembly.GetCustomAttributes(type))
            .OfType<T>();

    /// <summary>Checks what widget and filter registrations share: a code name identifier, a display name and a concrete type.</summary>
    /// <param name="identifier">The registered identifier.</param>
    /// <param name="displayName">The registered display name.</param>
    /// <param name="type">The registered type.</param>
    /// <param name="kind">"widget" or "filter", for the messages.</param>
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

    /// <summary>Checks a widget's minimum and default tile sizes against each other and the grid.</summary>
    /// <param name="attribute">The registration.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    private static void CheckSize(IReportWidgetAttribute attribute, List<string> errors)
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

    /// <summary>Finds the settings type of a widget.</summary>
    /// <param name="widgetType">The widget type.</param>
    /// <returns>The <c>TProperties</c> of the <see cref="ReportWidget{TProperties}"/> it derives from, or null for a widget without settings.</returns>
    private static Type? FindPropertiesType(Type widgetType)
    {
        for (var type = widgetType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ReportWidget<>))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
