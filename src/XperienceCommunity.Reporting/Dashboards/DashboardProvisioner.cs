using CMS.Helpers;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Creates dashboards in code, for example the ones a site starts with. Registered scoped by <c>AddXperienceReporting</c>. Checks no user's
/// permissions.
/// </summary>
public sealed class DashboardProvisioner
{
    private readonly ITileStore store;
    private readonly ReportRegistry registry;
    private readonly TileLayoutRules layoutRules;

    /// <summary>Creates the provisioner.</summary>
    /// <param name="store">Reads and writes dashboards and tiles.</param>
    /// <param name="registry">The registered data sources and widgets.</param>
    /// <param name="layoutRules">Checks the layout.</param>
    internal DashboardProvisioner(ITileStore store, ReportRegistry registry, TileLayoutRules layoutRules)
    {
        this.store = store;
        this.registry = registry;
        this.layoutRules = layoutRules;
    }

    /// <summary>
    /// Creates the dashboard and its tiles in one transaction, unless a dashboard already has the definition's code name: then nothing is
    /// written, because a user may have changed the dashboard, and the rest of the definition isn't checked.
    /// </summary>
    /// <param name="definition">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>The dashboard's ID and whether it was created.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="definition"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// When the definition can't be stored: an invalid name or default range, an unknown workspace, a data source or widget that isn't
    /// registered, a view its data source can't show, properties of another type than the component's, or a layout the grid can't hold. Nothing is written; the message
    /// names the tile and the problem.
    /// </exception>
    public async Task<DashboardProvisionResult> Ensure(DashboardDefinition definition, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (FindCodeNameProblem(definition.CodeName) is { } codeNameProblem)
        {
            throw new ArgumentException(codeNameProblem, nameof(definition));
        }

        if (await store.FindDashboard(definition.CodeName, cancellationToken) is { } existing)
        {
            return new DashboardProvisionResult(existing.Id, false);
        }

        int id = await store.AddDashboard(await ToStored(definition, cancellationToken), [.. definition.Tiles.Select(tile => ToStored(tile, registry))], [], cancellationToken);
        return new DashboardProvisionResult(id, true);
    }

    /// <summary>
    /// Creates the dashboard, or replaces the display name, default range, workspace and all tiles of the one that has its code name, in one
    /// transaction. Whatever a user changed on that dashboard is lost. A definition whose workspace is null, rather than empty, keeps the
    /// workspace of the replaced dashboard, so that leaving it out never opens a dashboard to more people. The filters it has stay besides the definition's, with the values it opens with unless the definition
    /// has others for the filter, and so does whether any chart item filters it.
    /// </summary>
    /// <param name="definition">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>The dashboard's ID and whether it was created rather than replaced.</returns>
    /// <exception cref="ArgumentException">When the definition can't be stored, by the rules of <see cref="Ensure"/>. Nothing is written.</exception>
    internal async Task<DashboardProvisionResult> Replace(DashboardDefinition definition, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (FindCodeNameProblem(definition.CodeName) is { } codeNameProblem)
        {
            throw new ArgumentException(codeNameProblem, nameof(definition));
        }

        if (await store.FindDashboard(definition.CodeName, cancellationToken) is not { } existing)
        {
            return await Ensure(definition, cancellationToken);
        }

        var dashboard = await ToStored(definition, cancellationToken) with { Id = existing.Id };

        // They stay, because the views that stay can set them.
        dashboard = dashboard with
        {
            Filters = [.. dashboard.Filters.Union(existing.Filters, StringComparer.OrdinalIgnoreCase)],
            FiltersByAnyItem = existing.FiltersByAnyItem,
            FilterValues = Sorted(dashboard.FilterValues.Concat(existing.FilterValues).DistinctBy(item => item.Key, StringComparer.OrdinalIgnoreCase)),
        };
        await store.ReplaceDashboard(definition.Workspace is null ? dashboard with { WorkspaceId = existing.WorkspaceId } : dashboard,
            [.. definition.Tiles.Select(tile => ToStored(tile, registry))], cancellationToken);
        return new DashboardProvisionResult(existing.Id, false);
    }

    /// <summary>Checks a dashboard's code name.</summary>
    /// <param name="codeName">The code name.</param>
    /// <returns>A description of the problem; null when the code name is valid.</returns>
    internal static string? FindCodeNameProblem(string? codeName) =>
        string.IsNullOrEmpty(codeName) || codeName.Length > DashboardInfo.NameMaxLength || !ValidationHelper.IsCodeName(codeName, false)
            ? $"The dashboard code name '{codeName}' is not a valid code name of at most {DashboardInfo.NameMaxLength} characters."
            : null;

    /// <summary>Checks a definition and turns it into the form the dashboard page stores, without its tiles. Reads the workspaces.</summary>
    /// <param name="definition">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard, without an ID.</returns>
    /// <exception cref="ArgumentException">When the definition has a problem; the message describes the first.</exception>
    private async Task<StoredDashboard> ToStored(DashboardDefinition definition, CancellationToken cancellationToken)
    {
        var workspaces = await store.ListWorkspaces(cancellationToken);
        if (FindProblems(definition, workspaces, index => $"'{definition.Tiles[index].Title}'").FirstOrDefault() is { } problem)
        {
            throw new ArgumentException($"Dashboard '{definition.CodeName}': {problem}", nameof(definition));
        }

        return new StoredDashboard(0, definition.CodeName, definition.DisplayName.Trim(), definition.DefaultRangeDays,
            string.IsNullOrEmpty(definition.Workspace) ? null : FindWorkspace(workspaces, definition.Workspace)!.Id)
        {
            Filters = (definition.Filters ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            FiltersByAnyItem = definition.FilterByAnyItem,
            FilterValues = Sorted(definition.FilterValues ?? FilterList.NoValues),
            Audience = definition.IsRestricted ? new SheetAudience(true, [], definition.Users) : SheetAudience.Everyone,
        };
    }

    /// <summary>Puts the values a dashboard opens with into the order the admin stores them in, so that equal ones compare equal.</summary>
    /// <param name="values">The values by filter identifier, each filter once.</param>
    /// <returns>The same values, sorted.</returns>
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> Sorted(IEnumerable<KeyValuePair<string, IReadOnlyList<string>>> values) =>
        values.ToDictionary(item => item.Key, item => FilterChoices.InOrder(item.Value)) is { Count: > 0 } any
            ? new SortedDictionary<string, IReadOnlyList<string>>(any, StringComparer.OrdinalIgnoreCase) : FilterList.NoValues;

    /// <summary>Finds a workspace by its code name, ignoring case.</summary>
    /// <param name="workspaces">The workspaces of the site.</param>
    /// <param name="codeName">The code name.</param>
    /// <returns>The workspace, or null when none has the code name.</returns>
    private static StoredWorkspace? FindWorkspace(IReadOnlyList<StoredWorkspace> workspaces, string codeName) =>
        workspaces.FirstOrDefault(workspace => string.Equals(workspace.CodeName, codeName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Checks everything but the code name by the rules of the dashboard's own forms and canvas, one problem at a time as the result is read.
    /// </summary>
    /// <param name="definition">The dashboard.</param>
    /// <param name="workspaces">The workspaces of the site.</param>
    /// <param name="nameTile">Gives the name of a tile in a description, by its position in the definition.</param>
    /// <returns>A description of each problem; none when the dashboard can be stored.</returns>
    internal IEnumerable<string> FindProblems(DashboardDefinition definition, IReadOnlyList<StoredWorkspace> workspaces, Func<int, string> nameTile)
    {
        if (string.IsNullOrWhiteSpace(definition.DisplayName) || definition.DisplayName.Trim().Length > DashboardInfo.DisplayNameMaxLength)
        {
            yield return $"The display name must have 1 to {DashboardInfo.DisplayNameMaxLength} characters.";
        }

        // The choices of the dashboard's settings form.
        if (definition.DefaultRangeDays is not (7 or 30 or 90))
        {
            yield return "The default range must be 7, 30 or 90 days.";
        }

        if (!string.IsNullOrEmpty(definition.Workspace) && FindWorkspace(workspaces, definition.Workspace) is null)
        {
            yield return $"There is no workspace with the code name '{definition.Workspace}'. The workspaces are: {string.Join(", ", workspaces.Select(workspace => workspace.CodeName))}.";
        }

        foreach (string? filter in (definition.Filters ?? []).Where(filter => string.IsNullOrEmpty(filter) || !registry.HasFilter(filter)))
        {
            yield return $"No filter is registered as '{filter}', and no data source offers one.";
        }

        var opensWith = definition.FilterValues ?? FilterList.NoValues;
        foreach (var (filter, values) in opensWith)
        {
            if (!(definition.Filters ?? []).Contains(filter, StringComparer.OrdinalIgnoreCase))
            {
                yield return $"The dashboard can't open with values of the filter '{filter}', because it isn't among its filters.";
            }
            else if (values is null || values.Count == 0 || values.Any(string.IsNullOrEmpty))
            {
                yield return $"The filter '{filter}' has no value, or an empty one, to open with. Leave the filter out of the values to open it at All.";
            }
        }

        if (opensWith.Keys.GroupBy(filter => filter, StringComparer.OrdinalIgnoreCase).FirstOrDefault(same => same.Count() > 1) is { } twice)
        {
            yield return $"The filter '{twice.Key}' has values to open with twice.";
        }

        if (definition.Tiles is null || definition.Tiles.Any(tile => tile is null))
        {
            yield return "The list of tiles is null or holds a null.";
            yield break;
        }

        foreach (var (index, tile) in definition.Tiles.Index())
        {
            if (FindProblem(tile, registry) is { } problem)
            {
                yield return $"Tile {nameTile(index)}: {problem}";
            }
        }

        // The tiles have no IDs yet; their position in the definition stands in for them.
        var layoutProblems = layoutRules.FindProblems(
            [.. definition.Tiles.Select((tile, index) => new TilePlacement(index, tile.X, tile.Y, tile.Width, tile.Height))],
            definition.Tiles.Index().ToDictionary(tile => tile.Index, tile => tile.Item.ComponentIdentifier),
            nameTile);
        foreach (string problem in layoutProblems)
        {
            yield return problem;
        }
    }

    /// <summary>Checks a tile's title, description, component, view and properties, not its place.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="registry">The registered data sources and widgets.</param>
    /// <returns>A description of the first problem; null when there is none.</returns>
    internal static string? FindProblem(TileDefinition tile, ReportRegistry registry)
    {
        if (string.IsNullOrWhiteSpace(tile.Title) || tile.Title.Trim().Length > TileInfo.TitleMaxLength)
        {
            return $"The title of a tile must have 1 to {TileInfo.TitleMaxLength} characters.";
        }

        if (tile.Description?.Trim().Length > TileInfo.DescriptionMaxLength)
        {
            return $"The description of a tile can have at most {TileInfo.DescriptionMaxLength} characters.";
        }

        if (string.IsNullOrEmpty(tile.ComponentIdentifier) || registry.FindComponent(tile.ComponentIdentifier) is not { } component)
        {
            return $"No data source or widget is registered as '{tile.ComponentIdentifier}'.";
        }

        if (tile.Properties is { } properties && properties.GetType() != component.SettingsType)
        {
            return component.SettingsType is null
                ? $"'{component.Identifier}' takes no properties."
                : $"The properties of '{component.Identifier}' must be of type {component.SettingsType.FullName}, not {properties.GetType().FullName}.";
        }

        var extenderTypes = component.SettingsTypes.Where(type => type != component.SettingsType).ToList();
        foreach (object? extenderProperties in tile.ExtenderProperties ?? [])
        {
            // Each type is taken once, so a second instance of it is refused too.
            if (extenderProperties is null || !extenderTypes.Remove(extenderProperties.GetType()))
            {
                return $"The extender properties of '{component.Identifier}' can hold one instance of the settings class of each of its extenders, and {extenderProperties?.GetType().FullName ?? "null"} isn't one or is there twice.";
            }
        }

        foreach (var (identifier, filter) in tile.Filters ?? new Dictionary<string, TileFilter>())
        {
            bool IsIt(ReportFilterRegistration filter) => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase);
            if (!component.Filters.Any(IsIt) && !component.OfferedFilters.Any(IsIt))
            {
                return $"'{component.Identifier}' doesn't read a filter '{identifier}'.";
            }

            if (filter.Rule is { Mode: TileFilterMode.Fixed, Values.Count: 0 })
            {
                return $"The filter '{identifier}' needs at least one fixed value.";
            }
        }

        return tile.View is null ? null
            : component.Schema is null ? $"'{component.Identifier}' is a custom widget, which has no view."
            : ReportViews.FindProblem(tile.View.View, component.Schema);
    }

    /// <summary>Turns a checked tile into the form the dashboard page stores.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="registry">The registered data sources and widgets.</param>
    /// <returns>The tile, without the ID of its dashboard or its own.</returns>
    internal static StoredTile ToStored(TileDefinition tile, ReportRegistry registry)
    {
        var component = registry.FindComponent(tile.ComponentIdentifier)!;
        return new StoredTile(0, component.Kind, component.Identifier, tile.View is null ? null : ReportViews.Write(tile.View.View),
            TileSettingsJson.Write([.. new[] { tile.Properties }.OfType<object>(), .. tile.ExtenderProperties ?? []]))
        {
            Title = tile.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(tile.Description) ? null : tile.Description.Trim(),
            Filters = FilterRules.Write((tile.Filters ?? new Dictionary<string, TileFilter>()).ToDictionary(filter => filter.Key, filter => filter.Value.Rule)),
            Placement = new TilePlacement(0, tile.X, tile.Y, tile.Width, tile.Height),
        };
    }
}
