using System.Reflection;
using System.Runtime.CompilerServices;

using CMS;
using CMS.Helpers;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Registration;

/// <summary>The registered data sources, widgets, filters and system dashboards, read once from the assembly attributes of discoverable assemblies.</summary>
internal sealed class ReportRegistry
{
    private readonly Dictionary<string, ReportComponentRegistration> components = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ReportFilterRegistration> filters = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ReportFilterRegistration> offeredFilters = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SystemDashboardRegistration> systemDashboards = new(StringComparer.OrdinalIgnoreCase);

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
        var registrations = discoverable.SelectMany(Read<RegisterReportComponentAttribute>).ToList();
        var extenders = ReadExtenders(discoverable, registrations, errors);
        foreach (var attribute in registrations)
        {
            if (Register(attribute, extenders[attribute.Identifier], errors) is { } registration && !components.TryAdd(attribute.Identifier, registration))
            {
                errors.Add($"{attribute.Identifier}: the identifier is registered more than once.");
            }
        }

        foreach (var attribute in discoverable.SelectMany(Read<ISystemDashboardAttribute>))
        {
            int problems = errors.Count;
            if (DashboardProvisioner.FindCodeNameProblem(attribute.CodeName) is { } problem)
            {
                errors.Add($"{attribute.DashboardType.FullName}: {problem}");
            }

            CheckConcrete(attribute.CodeName, attribute.DashboardType, "system dashboard", errors);
            if (errors.Count == problems && !systemDashboards.TryAdd(attribute.CodeName, new(attribute.CodeName, attribute.DashboardType)))
            {
                errors.Add($"{attribute.CodeName}: the system dashboard is registered more than once.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Report data source, extender, widget, filter and system dashboard registrations are not valid:{Environment.NewLine}- {string.Join($"{Environment.NewLine}- ", errors)}");
        }
    }

    /// <summary>Gets the registered data sources and widgets.</summary>
    public IReadOnlyCollection<ReportComponentRegistration> Components => components.Values;

    /// <summary>Gets the registered filters.</summary>
    public IReadOnlyCollection<ReportFilterRegistration> Filters => filters.Values;

    /// <summary>Gets the registered system dashboards.</summary>
    public IReadOnlyCollection<SystemDashboardRegistration> SystemDashboards => systemDashboards.Values;

    /// <summary>Finds a system dashboard by code name, ignoring case.</summary>
    /// <param name="codeName">The code name.</param>
    /// <returns>The registration, or null when no system dashboard is registered under it.</returns>
    public SystemDashboardRegistration? FindSystemDashboard(string codeName) => systemDashboards.GetValueOrDefault(codeName);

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

    /// <summary>Finds a filter that a dimension of a data source offers to dashboards, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example one a dashboard has.</param>
    /// <returns>The filter, not yet of a dashboard; null when no dimension offers it.</returns>
    public ReportFilterRegistration? FindOfferedFilter(string identifier) => offeredFilters.GetValueOrDefault(identifier);

    /// <summary>Tells whether a filter exists: a registered one, or one that a dimension of a data source offers.</summary>
    /// <param name="identifier">The identifier, whose case doesn't matter.</param>
    /// <returns>True when it does.</returns>
    public bool HasFilter(string identifier) => (FindFilter(identifier) ?? FindOfferedFilter(identifier)) is not null;

    /// <summary>Finds a filter that can work on a dashboard, whether it has the filter or not: a registered one, or one that a dimension offers.</summary>
    /// <param name="identifier">The identifier, whose case doesn't matter.</param>
    /// <param name="dashboard">The dashboard; null for registered filters only.</param>
    /// <returns>The filter; null when there is none.</returns>
    public ReportFilterRegistration? FindFilter(string identifier, StoredDashboard? dashboard) =>
        FindFilter(identifier) ?? (dashboard is not null && FindOfferedFilter(identifier) is { } offered ? offered with { DashboardId = dashboard.Id } : null);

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

    /// <summary>Reads the extenders and checks each on its own: its identifier, its type and that its data source exists.</summary>
    /// <param name="assemblies">The discoverable assemblies.</param>
    /// <param name="registrations">The registered data sources and widgets.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <returns>The usable extenders by the identifier of their data source, ignoring case, in the order they run.</returns>
    private static ILookup<string, IReportDataSourceExtenderAttribute> ReadExtenders(IEnumerable<Assembly> assemblies, IReadOnlyList<RegisterReportComponentAttribute> registrations, List<string> errors)
    {
        var usable = new Dictionary<string, IReportDataSourceExtenderAttribute>(StringComparer.OrdinalIgnoreCase);
        foreach (var extender in assemblies.SelectMany(Read<IReportDataSourceExtenderAttribute>))
        {
            int problems = errors.Count;
            CheckCommon(extender.Identifier, extender.Identifier, extender.ExtenderType, "extender", errors);
            if (!registrations.Any(registration => registration.Kind == ReportComponentKind.DataSource
                && string.Equals(registration.Identifier, extender.DataSourceIdentifier, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add($"{extender.Identifier}: it extends '{extender.DataSourceIdentifier}', which is not a registered data source.");
            }

            if (errors.Count == problems && !usable.TryAdd(extender.Identifier, extender))
            {
                errors.Add($"{extender.Identifier}: the extender identifier is registered more than once.");
            }
        }

        // Assemblies are read in no fixed order, so the identifier decides between extenders with the same Order.
        return usable.Values.OrderBy(extender => extender.Order).ThenBy(extender => extender.Identifier, StringComparer.OrdinalIgnoreCase)
            .ToLookup(extender => extender.DataSourceIdentifier, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Finds the filters a registration names, each once.</summary>
    /// <param name="owner">The identifier of the registration, for the messages.</param>
    /// <param name="identifiers">The filters' identifiers.</param>
    /// <param name="errors">Receives one sentence per filter that isn't registered.</param>
    /// <returns>The filters.</returns>
    private List<ReportFilterRegistration> FindFilters(string owner, string[]? identifiers, List<string> errors)
    {
        var found = new List<ReportFilterRegistration>();
        foreach (string? identifier in (identifiers ?? []).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (filters.TryGetValue(identifier ?? string.Empty, out var filter))
            {
                found.Add(filter);
            }
            else
            {
                errors.Add($"{owner}: the filter '{identifier}' is not registered.");
            }
        }

        return found;
    }

    /// <summary>Checks one data source or widget registration, and describes a data source with its extenders.</summary>
    /// <param name="attribute">The registration.</param>
    /// <param name="extenders">The data source's extenders, in the order they run.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <returns>The registration, or null when it has a problem.</returns>
    private ReportComponentRegistration? Register(RegisterReportComponentAttribute attribute, IEnumerable<IReportDataSourceExtenderAttribute> extenders, List<string> errors)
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

        var declared = FindFilters(attribute.Identifier, attribute.Filters, errors);
        var added = new List<ReportDataSourceExtenderRegistration>();
        foreach (var extender in extenders)
        {
            var own = FindFilters(extender.Identifier, extender.Filters, errors).Except(declared).ToList();
            declared.AddRange(own);
            added.Add(new(extender.Identifier, extender.ExtenderType, own, FindSettingsType(extender.ExtenderType)));
        }

        if (errors.Count > problems)
        {
            return null;
        }

        IReadOnlyList<ReportFilterRegistration> unapplied = [];
        var schema = attribute.Kind == ReportComponentKind.DataSource ? Describe(attribute, declared, added, errors, out unapplied) : null;
        var offered = schema is null ? [] : ReadOffered(attribute.Identifier, schema, errors);
        foreach (var field in schema?.Fields.Where(field => field is { Filter: not null, OfferedAs: null } && !declared.Exists(filter => string.Equals(filter.Identifier, field.Filter, StringComparison.OrdinalIgnoreCase))) ?? [])
        {
            errors.Add($"{attribute.Identifier}: the dimension '{field.Identifier}' links to the filter '{field.Filter}', which the data source doesn't read.");
        }

        foreach (var (filter, _) in schema?.FilterColumns.Where(column => schema.FindOffered(column.Filter) is null && !declared.Exists(filter => string.Equals(filter.Identifier, column.Filter, StringComparison.OrdinalIgnoreCase))) ?? [])
        {
            errors.Add($"{attribute.Identifier}: FilterBy names the filter '{filter}', which isn't in the registration's Filters.");
        }

        CheckSettings(FindSettingsType(attribute.ComponentType), added, errors);

        var records = CheckRecords(attribute, schema, errors);
        if (attribute.ShowsFixedContent && attribute.Filters.Length > 0)
        {
            errors.Add($"{attribute.Identifier}: it is registered as static, so it can't read filters; remove IsStatic or Filters.");
        }

        // Its tiles would look filtered and show everything.
        foreach (var filter in unapplied)
        {
            errors.Add($"{attribute.Identifier}: the registration names the filter '{filter.Identifier}', but nothing applies it; add FilterBy, or override Where.");
        }

        return errors.Count > problems
            ? null
            : new ReportComponentRegistration(attribute.Kind, attribute.Identifier, attribute.DisplayName, attribute.CustomerDataPlatformDisplayName,
                attribute.Description, attribute.IconName, attribute.Permission, declared, attribute.CacheMinutes, attribute.MinWidth, attribute.MinHeight,
                attribute.DefaultWidth, attribute.DefaultHeight, attribute.Availability, attribute.AllowAssistant, attribute.ComponentType, FindSettingsType(attribute.ComponentType), schema, added)
            {
                Records = records,
                OfferedFilters = offered,
                IsStatic = attribute.ShowsFixedContent,
            };
    }

    /// <summary>Reads the filters a data source's dimensions offer. Dimensions of several data sources that offer the same identifier share one filter, with the name found first.</summary>
    /// <param name="owner">The data source's identifier, for the messages.</param>
    /// <param name="schema">Its description.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <returns>The filters, in the order of the dimensions.</returns>
    private List<ReportFilterRegistration> ReadOffered(string owner, ReportSourceSchema schema, List<string> errors)
    {
        var found = new List<ReportFilterRegistration>();
        foreach (var field in schema.Fields.Where(field => field.OfferedAs is not null))
        {
            string identifier = field.Filter!;
            if (filters.ContainsKey(identifier))
            {
                errors.Add($"{owner}: the dimension '{field.Identifier}' offers the filter '{identifier}', which is registered already; use LinksTo and FilterBy for it, or another identifier.");
            }
            else if (!ValidationHelper.IsCodeName(identifier, false))
            {
                errors.Add($"{owner}: the dimension '{field.Identifier}' offers the filter '{identifier}', whose identifier is not a valid code name.");
            }
            else
            {
                offeredFilters.TryAdd(identifier, new(identifier, field.OfferedAs!, typeof(FieldFilter)));
                found.Add(offeredFilters[identifier]);
            }
        }

        return found;
    }

    /// <summary>Reads what people need to list the records of a data source or widget, and checks that it can give them.</summary>
    /// <param name="attribute">The registration.</param>
    /// <param name="schema">A data source's description; null for a widget.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <returns>The permissions; empty when nobody can list the records.</returns>
    private static List<RecordsPermissionAttribute> CheckRecords(RegisterReportComponentAttribute attribute, ReportSourceSchema? schema, List<string> errors)
    {
        var permissions = attribute.ComponentType.GetCustomAttributes<RecordsPermissionAttribute>(inherit: false).ToList();
        if (permissions.Count == 0)
        {
            if (schema is { HasRows: true })
            {
                errors.Add($"{attribute.Identifier}: it offers the Rows view, whose rows are single records, so it needs RecordsPermission to say who may see them.");
            }

            return permissions;
        }

        bool namesWorkspaces = Overrides(attribute.ComponentType, nameof(ReportDataSource.GetWorkspaces));
        if (schema?.Places.Any(place => place.ApplicationType is not null) == true && !namesWorkspaces)
        {
            errors.Add($"{attribute.Identifier}: it calls InWorkspace, so it must name the workspaces its tiles read in GetWorkspaces.");
        }

        if (schema?.Places.Any(place => place.ApplicationType is null) == true && !namesWorkspaces
            && !permissions.Exists(permission => permission.Application is { } application && AdminApplications.ChannelTypeOf(application) is not null))
        {
            errors.Add($"{attribute.Identifier}: it calls InChannel, so it must name the channels its tiles read in GetWorkspaces, or a channel application in RecordsPermission.");
        }

        if (permissions.Exists(permission => permission.Application is not null && string.IsNullOrWhiteSpace(permission.Application)))
        {
            errors.Add($"{attribute.Identifier}: RecordsPermission names an empty application.");
        }

        if (permissions.Exists(permission => string.IsNullOrWhiteSpace(permission.Permission) || !Enum.IsDefined(permission.Availability)))
        {
            errors.Add($"{attribute.Identifier}: RecordsPermission has an empty Permission, or an Availability that is not a defined value.");
        }

        if (permissions.Exists(permission => permission.Application is null) && !namesWorkspaces)
        {
            errors.Add($"{attribute.Identifier}: RecordsPermission names no application, so the class must name what people need to view in GetWorkspaces.");
        }

        if (attribute.Kind == ReportComponentKind.Widget && !Overrides(attribute.ComponentType, nameof(ReportWidget.LoadRecords)))
        {
            errors.Add($"{attribute.Identifier}: it has RecordsPermission, but doesn't override LoadRecords.");
        }

        if (schema is { HasRecords: false })
        {
            errors.Add($"{attribute.Identifier}: it has RecordsPermission, but describes no records; add Rows, or RecordsOnly to leave out the Rows view.");
        }
        else if (schema is { AppliesSelection: false })
        {
            // Such a source would list records of every group, whichever one was selected.
            errors.Add($"{attribute.Identifier}: it has RecordsPermission and answers queries itself, so it must apply their Selection and say so with AppliesSelection.");
        }

        return permissions;
    }

    /// <summary>Tells whether a data source or widget overrides a method of the library's base classes.</summary>
    /// <param name="componentType">Its class.</param>
    /// <param name="method">The method's name.</param>
    /// <returns>True when a class of its own declares the method.</returns>
    private static bool Overrides(Type componentType, string method)
    {
        Type[] bases = [typeof(ReportDataSource), typeof(ReportDataSource<>), typeof(ReportWidget), typeof(ReportWidget<>)];
        return componentType.GetMethods().Any(found => found.Name == method && found.DeclaringType is { } declaring
            && !bases.Contains(declaring.IsGenericType ? declaring.GetGenericTypeDefinition() : declaring));
    }

    /// <summary>Runs a data source's description, then its extenders', and checks the whole.</summary>
    /// <param name="attribute">The data source's registration; its type is concrete.</param>
    /// <param name="declared">The filters the data source reads, with those its extenders add.</param>
    /// <param name="extenders">The data source's extenders, in the order they run.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    /// <param name="unapplied">The filters nothing applies: no <c>FilterBy</c> names them, and whoever declares them adds no conditions.</param>
    /// <returns>The description; usable only when no problem was added.</returns>
    private static ReportSourceSchema? Describe(RegisterReportComponentAttribute attribute, IReadOnlyList<ReportFilterRegistration> declared,
        IReadOnlyList<ReportDataSourceExtenderRegistration> extenders, List<string> errors, out IReadOnlyList<ReportFilterRegistration> unapplied)
    {
        // Describe declares fields only, so it runs once here on an instance without its injected services, before any container exists.
        var source = (ReportDataSource)RuntimeHelpers.GetUninitializedObject(attribute.ComponentType);
        unapplied = [];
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

        // Checked before its extenders run, so a problem is reported for the one that causes it.
        var problems = new List<string>();
        var schema = builder.Build(problems);
        errors.AddRange(problems.Select(problem => $"{attribute.Identifier}: {problem}"));
        if (problems.Count > 0)
        {
            return schema;
        }

        var applied = source.HasOwnConditions ? declared.Except(extenders.SelectMany(extender => extender.Filters)).ToList() : [];
        foreach (var registration in extenders)
        {
            if (builder.Sql is not { } sql)
            {
                errors.Add($"{registration.Identifier}: it extends '{attribute.Identifier}', which is not an SQL data source.");
                continue;
            }

            var extender = (SqlReportDataSourceExtender)RuntimeHelpers.GetUninitializedObject(registration.ExtenderType);
            try
            {
                sql.Extend(extender);
            }
            catch (Exception exception)
            {
                errors.Add($"{registration.Identifier}: Describe threw {exception.GetType().Name}: {exception.Message}");
                return null;
            }

            if (extender.HasConditions)
            {
                applied.AddRange(registration.Filters);
            }

            schema = builder.Build(problems);
            if (problems.Count > 0)
            {
                errors.AddRange(problems.Select(problem => $"{registration.Identifier}, extending {attribute.Identifier}: {problem}"));
                return schema;
            }
        }

        unapplied = [.. declared.Where(filter => !applied.Contains(filter)
            && !schema.FilterColumns.Any(column => string.Equals(filter.Identifier, column.Filter, StringComparison.OrdinalIgnoreCase)))];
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

        CheckConcrete(identifier, type, kind, errors);
    }

    /// <summary>Checks that dependency injection can create a registered type.</summary>
    /// <param name="identifier">The registered identifier.</param>
    /// <param name="type">The registered type.</param>
    /// <param name="kind">What it is, for the message.</param>
    /// <param name="errors">Receives one sentence when it can't.</param>
    private static void CheckConcrete(string identifier, Type type, string kind, List<string> errors)
    {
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

    /// <summary>Checks that a tile can store and edit the settings of a data source and its extenders together: no two have the same name.</summary>
    /// <param name="ownType">The data source's settings type; null when it has none.</param>
    /// <param name="extenders">Its extenders, in the order they run.</param>
    /// <param name="errors">Receives one sentence per problem.</param>
    private static void CheckSettings(Type? ownType, IEnumerable<ReportDataSourceExtenderRegistration> extenders, List<string> errors)
    {
        // A tile stores a setting by its JSON name, and the settings form knows it by its property's.
        static IEnumerable<string> Names(Type type) =>
            TileSettingsJson.Fields(type).Select(field => field.Name).Concat(type.GetProperties().Select(property => property.Name)).Distinct(StringComparer.OrdinalIgnoreCase);

        var types = new HashSet<Type>();
        var owners = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        foreach (var (identifier, type) in extenders.Select(extender => (extender.Identifier, extender.SettingsType)).Prepend((string.Empty, ownType)))
        {
            // Extenders that share a settings class share its settings.
            if (type is null || !types.Add(type))
            {
                continue;
            }

            foreach (string name in Names(type).Where(name => !owners.TryAdd(name, type)))
            {
                errors.Add($"{identifier}: the setting '{name}' of {type.FullName} is also a setting of {owners[name].FullName}, and a tile stores them together. Give it another name.");
            }
        }
    }

    /// <summary>Finds the settings type of a data source or extender, or the properties type of a widget.</summary>
    /// <param name="componentType">The registered type.</param>
    /// <returns>
    /// The type argument of the <see cref="ReportDataSource{TSettings}"/>, <see cref="SqlReportDataSourceExtender{TSettings}"/> or
    /// <see cref="ReportWidget{TProperties}"/> it derives from, or null when it has none.
    /// </returns>
    private static Type? FindSettingsType(Type componentType)
    {
        for (var type = componentType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() is var definition
                && (definition == typeof(ReportWidget<>) || definition == typeof(ReportDataSource<>) || definition == typeof(SqlReportDataSourceExtender<>)))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
