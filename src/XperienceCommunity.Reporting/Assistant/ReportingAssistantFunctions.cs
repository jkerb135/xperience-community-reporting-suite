using System.Collections;
using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Assistant;

/// <summary>
/// What an AI assistant can do with dashboards: list data sources and widgets, and read, save and check dashboards. Checks no user's
/// permissions, which is the caller's job, and never returns report data.
/// </summary>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="store">Reads dashboards and tiles.</param>
/// <param name="provisioner">Checks and writes dashboards.</param>
/// <param name="loader">Loads tiles to check them.</param>
/// <param name="rules">Checks settings against the validation rules on their class.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="options">The longest range, the currency, and which data sources are included.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="services">Creates the options providers of settings.</param>
internal sealed class ReportingAssistantFunctions(
    ReportRegistry registry,
    ITileStore store,
    DashboardProvisioner provisioner,
    TileLoader loader,
    TileSettingsRules rules,
    CustomerDataPlatformDetector customerDataPlatform,
    IOptions<ReportingOptions> options,
    TimeProvider timeProvider,
    IServiceProvider services)
{
    /// <summary>The width given to a tile whose component, and so its default size, is unknown, to find its other problems.</summary>
    private const int UnknownWidth = 4;

    /// <summary>The height given to a tile whose component is unknown.</summary>
    private const int UnknownHeight = 3;

    /// <summary>Describes and reads settings.</summary>
    private readonly AssistantSettings settings = new(services, rules);

    /// <summary>Gets the most days <see cref="Check"/> loads.</summary>
    public int MaxRangeDays => options.Value.MaxRangeDays;

    /// <summary>Lists the registered data sources and widgets, including those that don't work with this site's contact model. Those not included on the site are left out.</summary>
    /// <returns>The components by identifier.</returns>
    public IReadOnlyList<AssistantComponent> ListComponents()
    {
        bool withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        return [.. Included().OrderBy(component => component.Identifier, StringComparer.OrdinalIgnoreCase).Select(component => new AssistantComponent(
            component.Identifier,
            component.Kind == ReportComponentKind.DataSource ? "dataSource" : "widget",
            component.DisplayNameFor(withCustomerDataPlatform),
            component.Description,
            component.Schema is { } schema ? [.. ReportViews.Offered(schema).Select(Name)] : null,
            component.Schema?.InCurrency(options.Value.CurrencyCode).Fields.Where(field => field.Kind == ReportFieldKind.Measure)
                .Select(field => new AssistantMeasure(field.Identifier, field.DisplayName, $"{Name(field.Format!.Kind)} {field.Format.CurrencyCode}".TrimEnd(), field.Additive))
                .ToList(),
            component.Schema is not { } described ? null :
            [
                .. described.Fields.Where(field => field.Kind != ReportFieldKind.Measure)
                    .Select(field => new AssistantField(field.Identifier, field.DisplayName, field.Kind == ReportFieldKind.Time ? "time" : Name(field.DimensionType))),
                .. described.Dates.Where(date => date.IsAdditional).Select(date => new AssistantField(date.Identifier, date.DisplayName, "additionalTime")),
            ],
            component.SettingsTypes.Count > 0,
            [.. component.Filters.Concat(component.OfferedFilters).Select(filter => new AssistantFilter(filter.Identifier, filter.DisplayName))],
            component.DefaultWidth,
            component.DefaultHeight,
            component.MinWidth,
            component.MinHeight,
            component.Availability switch
            {
                ReportAvailability.WithCustomerDataPlatform => "only with Customer Data Platform",
                ReportAvailability.WithoutCustomerDataPlatform => "only without Customer Data Platform",
                ReportAvailability.Always or _ => "with and without Customer Data Platform",
            },
            component.IsAvailable(withCustomerDataPlatform)))];
    }

    /// <summary>Describes the settings of a data source or widget. May read the database, to list choices.</summary>
    /// <param name="identifier">The data source's or widget's identifier.</param>
    /// <param name="cancellationToken">Cancels listing choices.</param>
    /// <returns>The settings, empty when it has none; null when nothing is registered under the identifier.</returns>
    public async Task<IReadOnlyList<AssistantSetting>?> GetSettings(string identifier, CancellationToken cancellationToken) =>
        registry.FindComponent(identifier) is { } component ? await settings.Describe(component.SettingsTypes, cancellationToken) : null;

    /// <summary>Lists the dashboards.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name.</returns>
    public async Task<IReadOnlyList<AssistantDashboardSummary>> ListDashboards(CancellationToken cancellationToken) =>
        [.. (await store.ListDashboards(cancellationToken))
            .Select(item => new AssistantDashboardSummary(item.Dashboard.CodeName, item.Dashboard.DisplayName, item.TileCount))];

    /// <summary>Reads a dashboard in the shape <see cref="Save"/> takes.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboard, or null when none has the code name.</returns>
    public async Task<AssistantDashboard?> GetDashboard(string codeName, CancellationToken cancellationToken) =>
        await store.FindDashboard(codeName, cancellationToken) is { } dashboard
            ? new AssistantDashboard(dashboard.CodeName, dashboard.DisplayName, dashboard.DefaultRangeDays, await FindWorkspace(dashboard, cancellationToken),
                [.. (await store.List(dashboard.Id, cancellationToken)).Select(ToAssistant)])
            {
                Filters = dashboard.Filters,
                FilterValues = dashboard.FilterValues.Count == 0 ? null : dashboard.FilterValues,
            }
            : null;

    /// <summary>
    /// Creates a dashboard, or replaces an existing one when asked, in one transaction. Tiles without a position go to the first free spots.
    /// Nothing is written when anything is wrong.
    /// </summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="replace">Whether to replace the dashboard that already has the code name; without it, that is a problem.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <param name="users">The IDs of the users who can see a new dashboard besides administrators; null for none. A replaced one keeps who can see it.</param>
    /// <returns>What was done, or every problem found.</returns>
    public async Task<AssistantSaveResult> Save(AssistantDashboard dashboard, bool replace, CancellationToken cancellationToken, IReadOnlyList<int>? users = null)
    {
        ArgumentNullException.ThrowIfNull(dashboard);
        IReadOnlyList<AssistantTile> tiles = [.. (dashboard.Tiles ?? []).Select(tile => tile ?? new AssistantTile())];
        string NameTile(int index) => $"{index + 1} '{tiles[index].Title}'";

        var problems = new List<string>();
        if (dashboard.Tiles is null)
        {
            // Read as no tiles, a missing list would delete every tile of a replaced dashboard.
            problems.Add("The list of tiles is missing. Send an empty list for a dashboard without tiles.");
        }

        StoredDashboard? existing = null;
        if (DashboardProvisioner.FindCodeNameProblem(dashboard.CodeName) is { } codeNameProblem)
        {
            problems.Add(codeNameProblem);
        }
        else
        {
            existing = await store.FindDashboard(dashboard.CodeName, cancellationToken);
            if (existing is not null && !replace)
            {
                problems.Add(AlreadyExists(dashboard.CodeName));
            }
        }

        var places = Place(tiles);
        var definitions = new List<TileDefinition>();
        foreach (var (index, tile) in tiles.Index())
        {
            var (tileDefinition, tileProblems) = await ToDefinition(tile, places[index], cancellationToken);
            definitions.Add(tileDefinition);
            problems.AddRange(tileProblems.Select(problem => $"Tile {NameTile(index)}: {problem}"));
        }

        bool IsUsable(string filter) => existing?.Has(filter) != true || registry.HasFilter(filter);
        var definition = new DashboardDefinition(dashboard.CodeName, dashboard.DisplayName, definitions)
        {
            DefaultRangeDays = dashboard.DefaultRangeDays,
            Workspace = dashboard.Workspace,

            // One that the replaced dashboard already has may be gone by now, which isn't the assistant's mistake. It stays with its values.
            Filters = [.. (dashboard.Filters ?? []).Where(IsUsable)],
            FilterValues = (dashboard.FilterValues ?? FilterList.NoValues).Where(item => IsUsable(item.Key)).ToDictionary(),

            // Only for a new dashboard; replacing one keeps who can see it.
            IsRestricted = true,
            Users = users ?? [],
        };
        problems.AddRange(provisioner.FindProblems(definition, await store.ListWorkspaces(cancellationToken), NameTile));
        if (definitions.Any(tile => registry.FindComponent(tile.ComponentIdentifier) is null))
        {
            problems.Add($"The registered data sources and widgets are: {string.Join(", ", Included().Select(component => component.Identifier))}.");
        }

        problems.AddRange((await FindNotIncluded(dashboard.CodeName, definitions, replace, cancellationToken))
            .Select(identifier => $"New tiles can't use '{identifier}': it isn't included on this site. A developer includes it in AddXperienceReporting."));

        if (problems.Count > 0)
        {
            return new AssistantSaveResult("refused", dashboard.CodeName, problems);
        }

        var result = replace
            ? await provisioner.Replace(definition, cancellationToken)
            : await provisioner.Ensure(definition, cancellationToken);
        return result.Created ? new AssistantSaveResult("created", dashboard.CodeName, null)
            : replace ? new AssistantSaveResult("replaced", dashboard.CodeName, null)

            // Someone else created it since the check above.
            : new AssistantSaveResult("refused", dashboard.CodeName, [AlreadyExists(dashboard.CodeName)]);
    }

    /// <summary>Lists the data sources and widgets new tiles may use on this site.</summary>
    /// <returns>The registrations.</returns>
    private IEnumerable<ReportComponentRegistration> Included() => registry.Components.Where(component => options.Value.IsIncluded(component.Identifier));

    /// <summary>Finds the data sources of a dashboard that aren't included on this site. Reads the database.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="tiles">Its new tiles.</param>
    /// <param name="replace">Whether a dashboard is replaced: one that already has tiles of such a data source keeps them.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The identifiers, each once.</returns>
    private async Task<IReadOnlyList<string>> FindNotIncluded(string codeName, IReadOnlyList<TileDefinition> tiles, bool replace, CancellationToken cancellationToken)
    {
        var notIncluded = tiles.Select(tile => tile.ComponentIdentifier).Where(identifier => !options.Value.IsIncluded(identifier)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (notIncluded.Count == 0 || !replace || await store.FindDashboard(codeName, cancellationToken) is not { } existing)
        {
            return notIncluded;
        }

        var kept = (await store.List(existing.Id, cancellationToken)).Select(tile => tile.ComponentIdentifier);
        return [.. notIncluded.Except(kept, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Loads every tile of a dashboard, one after the other, with no filter selected, and tells how each went without giving any of its data.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="days">The days loaded, ending today; null for the dashboard's default range.</param>
    /// <param name="cancellationToken">Cancels the loads.</param>
    /// <returns>The tiles' states, or null when no dashboard has the code name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="days"/> is below 1 or above <see cref="MaxRangeDays"/>.</exception>
    public async Task<AssistantCheckResult?> Check(string codeName, int? days, CancellationToken cancellationToken)
    {
        if (days < 1 || days > MaxRangeDays)
        {
            throw new ArgumentOutOfRangeException(nameof(days));
        }

        if (await store.FindDashboard(codeName, cancellationToken) is not { } dashboard)
        {
            return null;
        }

        var to = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var from = to.AddDays(1 - (days ?? dashboard.DefaultRangeDays));
        var states = new List<AssistantTileState>();
        // Nobody is signed in here: the developer's local assistant has no user ID, and gets no data, only what state the tiles are in.
        var assistant = new ReportViewer(null, _ => Task.FromResult(true), _ => Task.FromResult(true));
        foreach (var tile in await store.List(dashboard.Id, cancellationToken))
        {
            var outcome = await loader.Load(dashboard.Id, tile.Placement.TileId, assistant, from, to, new Dictionary<string, IReadOnlyList<string>>(),
                canUpdate: true, cancellationToken);
            var (shape, count) = Measure(outcome.Result);

            // The message of an empty result is written by the widget and could hold data, so the library's own replaces it.
            states.Add(new AssistantTileState(tile.Title, tile.ComponentIdentifier, Name(outcome.State),
                outcome.Result is EmptyReportResult empty ? empty.ForAssistants : outcome.Message, shape, count));
        }

        return new AssistantCheckResult(from, to, states);
    }

    /// <summary>
    /// Writes a dashboard as C#, to keep in source control and create on another site with <see cref="DashboardProvisioner.Ensure"/>. A value
    /// that is an ID of this database gets a comment. May read the database, to name what the IDs stand for.
    /// </summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The code and what stops it from repeating the dashboard; null when no dashboard has the code name.</returns>
    public async Task<AssistantCode?> GetCode(string codeName, CancellationToken cancellationToken)
    {
        if (await store.FindDashboard(codeName, cancellationToken) is not { } dashboard)
        {
            return null;
        }

        var problems = new List<string>();
        var described = new Dictionary<Type, IReadOnlyList<AssistantSetting>>();
        var tiles = new List<TileDefinition>();
        foreach (var tile in await store.List(dashboard.Id, cancellationToken))
        {
            var definition = ToDefinition(tile, dashboard, problems);
            tiles.Add(definition);
            foreach (var settingsType in definition.ExtenderProperties.Prepend(definition.Properties).OfType<object>().Select(one => one.GetType()).Where(type => !described.ContainsKey(type)))
            {
                described[settingsType] = await settings.Describe(settingsType, cancellationToken);
            }
        }

        var result = new DashboardDefinition(dashboard.CodeName, dashboard.DisplayName, tiles)
        {
            DefaultRangeDays = dashboard.DefaultRangeDays,
            Workspace = await FindWorkspace(dashboard, cancellationToken),
            IsRestricted = dashboard.Audience.IsRestricted,
            Filters = [.. dashboard.Filters.Where(registry.HasFilter)],
            FilterValues = dashboard.FilterValues.Where(item => registry.HasFilter(item.Key)).ToDictionary(),
            FilterByAnyItem = dashboard.FiltersByAnyItem,
        };
        problems.AddRange(dashboard.Filters.Except(result.Filters).Select(filter => $"The filter '{filter}' no longer exists, so it was left out."));
        if (dashboard.WorkspaceId is not null && result.Workspace is null)
        {
            problems.Add("The dashboard's workspace was deleted, so the code creates a dashboard shared with everyone. Set another workspace.");
        }

        if (dashboard.Audience.IsRestricted)
        {
            problems.Add("Only some people can see this dashboard. The code doesn't say who, so it creates one for administrators only, until someone chooses roles and users on its General page.");
        }

        problems.AddRange(provisioner.FindProblems(result, await store.ListWorkspaces(cancellationToken), index => $"'{tiles[index].Title}'"));
        string code = DashboardCode.Write(result, identifier => registry.FindComponent(identifier)?.Schema,
            (type, name, value) => FindIdNote(described[type].First(setting => setting.Name == name), value));
        return new AssistantCode(code, problems.Count == 0 ? null : problems);
    }

    /// <summary>Finds the code name of a dashboard's workspace. Reads the database.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The code name; null when the dashboard is shared or its workspace was deleted.</returns>
    private async Task<string?> FindWorkspace(StoredDashboard dashboard, CancellationToken cancellationToken) =>
        (await store.ListWorkspaces(cancellationToken)).FirstOrDefault(workspace => workspace.Id == dashboard.WorkspaceId)?.CodeName;

    /// <summary>Gives a stored tile as a definition. A view or settings that can't be used are left out, as the tile shows without them.</summary>
    /// <param name="tile">The stored tile.</param>
    /// <param name="dashboard">Its dashboard, for the filters its tiles can read.</param>
    /// <param name="problems">Receives what was left out.</param>
    /// <returns>The definition.</returns>
    private TileDefinition ToDefinition(StoredTile tile, StoredDashboard dashboard, List<string> problems)
    {
        var component = registry.FindComponent(tile.ComponentIdentifier);
        ReportView? view = null;
        if (component?.Schema is { } schema && !string.IsNullOrWhiteSpace(tile.View))
        {
            if (ReportViews.TryRead(tile.View, out var storedView) && storedView is not null && ReportViews.FindProblem(storedView, schema) is null)
            {
                view = new ReportView(storedView);
            }
            else
            {
                problems.Add($"Tile '{tile.Title}': its view no longer fits the data source and was left out.");
            }
        }

        TileSettings? stored = null;
        if (component is not null && !string.IsNullOrWhiteSpace(tile.Properties) && !TileSettings.TryRead(tile.Properties, component, out stored))
        {
            stored = null;
            problems.Add($"Tile '{tile.Title}': its settings can't be read and were left out.");
        }

        var filters = new Dictionary<string, TileFilter>();
        foreach (var (identifier, rule) in FilterRules.Read(tile.Filters))
        {
            if (component?.FiltersOn(dashboard).Any(filter => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase)) == true)
            {
                filters[identifier] = new TileFilter(rule);
            }
            else
            {
                problems.Add($"Tile '{tile.Title}': its data source or widget no longer reads the filter '{identifier}', so the tile's rule for it was left out.");
            }
        }

        return new TileDefinition(tile.ComponentIdentifier, tile.Title, tile.Placement.X, tile.Placement.Y, tile.Placement.Width, tile.Placement.Height)
        {
            Description = tile.Description,
            View = view,
            Properties = stored?.Own,

            // An extender's defaults go without saying.
            ExtenderProperties = [.. stored?.OfExtenders.Where(one => !TileSettingsJson.IsDefault(one)) ?? []],
            Filters = filters,
        };
    }

    /// <summary>Gives the comment for a setting whose value is an ID of this database, which another site's database doesn't share.</summary>
    /// <param name="setting">The setting.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The comment on one line, with the names the IDs stand for when they are known; null when the value holds no such ID.</returns>
    private static string? FindIdNote(AssistantSetting setting, object? value)
    {
        if (!setting.PickedFromSite)
        {
            return null;
        }

        var values = value is string or not IEnumerable ? [value] : ((IEnumerable)value).Cast<object?>();
        var ids = values.Select(item => Convert.ToString(item, CultureInfo.InvariantCulture))
            .Where(item => long.TryParse(item, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .Select(id => setting.Choices?.FirstOrDefault(choice => choice.Value.ToString() == id)?.Text is { Length: > 0 } text ? $"{id} = {DashboardCode.Text(text)}" : id)
            .ToList();
        return ids.Count == 0 ? null : $"ID in the database this code came from ({string.Join(", ", ids)}). Look it up on the site instead.";
    }

    /// <summary>Gives the shape of a result and the number of its points or rows.</summary>
    /// <param name="result">The result, or null when nothing loaded.</param>
    /// <returns>The shape and count; nulls when nothing loaded.</returns>
    private static (string? Shape, int? Count) Measure(ReportResult? result) => result switch
    {
        KpiResult => ("number", 1),
        SeriesResult series => ("series", series.Series.Sum(line => line.Points.Count)),
        BreakdownResult breakdown => ("breakdown", breakdown.Rows.Count),
        GroupedResult grouped => ("grouped", grouped.Categories.Count),
        TableResult table => ("table", table.Rows.Count),
        TextResult => ("text", 1),
        EmptyReportResult => ("empty", 0),
        _ => (null, null),
    };

    /// <summary>Describes the refusal to overwrite a dashboard.</summary>
    /// <param name="codeName">The code name.</param>
    /// <returns>The problem.</returns>
    private static string AlreadyExists(string codeName) => $"A dashboard with the code name '{codeName}' already exists, and replacing it wasn't asked for.";

    /// <summary>
    /// Decides where each tile goes: tiles with a position stay there, then the others take the first free spots in order. A tile whose size
    /// the grid can't hold goes below the rest; the layout check refuses it.
    /// </summary>
    /// <param name="tiles">The tiles.</param>
    /// <returns>A place for each tile, in the same order.</returns>
    private TilePlacement[] Place(IReadOnlyList<AssistantTile> tiles)
    {
        static bool Fits(TilePlacement place) => place.Width is >= 1 and <= TileLayoutRules.Columns && place.Height is >= 1 and <= TileLayoutRules.MaxHeight;
        bool IsPositioned(TilePlacement place) => tiles[place.TileId].X is not null || tiles[place.TileId].Y is not null;

        var places = tiles.Select((tile, index) =>
        {
            var component = registry.FindComponent(tile.Component ?? string.Empty);
            return new TilePlacement(index, tile.X ?? 0, tile.Y ?? 0, tile.Width ?? component?.DefaultWidth ?? UnknownWidth, tile.Height ?? component?.DefaultHeight ?? UnknownHeight);
        }).ToArray();
        var taken = places.Where(place => IsPositioned(place) && Fits(place)).ToList();
        foreach (var place in places.Where(place => !IsPositioned(place)).ToList())
        {
            if (Fits(place))
            {
                var (x, y) = TileLayoutRules.Place(taken, place.Width, place.Height);
                places[place.TileId] = place with { X = x, Y = y };
                taken.Add(places[place.TileId]);
            }
            else
            {
                places[place.TileId] = place with { Y = places.Length * TileLayoutRules.MaxHeight };
            }
        }

        return places;
    }

    /// <summary>Turns a tile into its definition, leaving out a view or settings that can't be read.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="place">Where it goes.</param>
    /// <param name="cancellationToken">Cancels checking the settings.</param>
    /// <returns>The definition, and the problems the check of a definition can't find, with the valid choices of a view it refuses.</returns>
    private async Task<(TileDefinition Definition, IReadOnlyList<string> Problems)> ToDefinition(AssistantTile tile, TilePlacement place, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        if ((tile.X is null) != (tile.Y is null))
        {
            problems.Add("Give both x and y, or neither.");
        }

        var component = registry.FindComponent(tile.Component ?? string.Empty);
        TileView? view = null;
        if (tile.View is { } wanted)
        {
            view = ReadView(wanted, problems);
            if (component?.Schema is { } schema && (view is null || ReportViews.FindProblem(view, schema) is not null))
            {
                string List(bool measures) => string.Join(", ", schema.Fields.Where(field => field.Kind == ReportFieldKind.Measure == measures).Select(field => field.Identifier));
                problems.Add($"'{component.Identifier}' offers the views: {string.Join(", ", ReportViews.Offered(schema).Select(Name))}; "
                    + $"measures: {List(measures: true)}; fields: {List(measures: false)}; dates: {string.Join(", ", schema.Dates.Select(date => date.Identifier))}.");
            }
        }

        TileSettings? given = null;
        if (tile.Settings is { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } json && component is not null)
        {
            if (component.SettingsTypes.Count == 0)
            {
                problems.Add($"'{component.Identifier}' takes no settings.");
            }
            else
            {
                (given, var settingsProblems) = await settings.Read(json, component, cancellationToken);
                problems.AddRange(settingsProblems);
            }
        }

        var filters = new Dictionary<string, TileFilter>();
        foreach (var (identifier, rule) in tile.Filters ?? new Dictionary<string, AssistantTileFilter>())
        {
            if (Parse<TileFilterMode>(rule?.Mode) is { } mode)
            {
                filters[identifier] = mode == TileFilterMode.Fixed ? TileFilter.Fixed([.. rule!.Values ?? []]) : TileFilter.Ignored;
            }
            else
            {
                problems.Add($"There is no filter mode '{rule?.Mode}'. The modes are: {string.Join(", ", Enum.GetValues<TileFilterMode>().Select(Name))}.");
            }
        }

        return (new TileDefinition(tile.Component ?? string.Empty, tile.Title ?? string.Empty, place.X, place.Y, place.Width, place.Height)
        {
            Description = tile.Description,
            View = view is null ? null : new ReportView(view),
            Properties = given?.Own,
            ExtenderProperties = [.. given?.OfExtenders ?? []],
            Filters = filters,
        }, problems);
    }

    /// <summary>Reads a view an assistant gives; whether it fits its data source isn't checked.</summary>
    /// <param name="view">The view.</param>
    /// <param name="problems">Receives an unknown view, time bucket, comparison or arrangement.</param>
    /// <returns>The view, or null when it had a problem.</returns>
    private static TileView? ReadView(AssistantView view, List<string> problems)
    {
        var kind = Parse<ReportViewKind>(view.Kind);
        var grain = view.Grain is null ? ReportGrain.Day : Parse<ReportGrain>(view.Grain);
        if (kind is null)
        {
            problems.Add($"There is no view '{view.Kind}'.");
        }

        if (grain is null)
        {
            problems.Add($"There is no grain '{view.Grain}'. The grains are: {string.Join(", ", Enum.GetValues<ReportGrain>().Select(Name))}.");
        }

        var compare = view.Compare is null ? ReportComparison.None : Parse<ReportComparison>(view.Compare);
        if (compare is null)
        {
            problems.Add($"There is no comparison '{view.Compare}'. The comparisons are: {string.Join(", ", Enum.GetValues<ReportComparison>().Select(Name))}.");
        }

        var arrangement = view.Arrangement is null ? ReportArrangement.Clustered : Parse<ReportArrangement>(view.Arrangement);
        if (arrangement is null)
        {
            problems.Add($"There is no arrangement '{view.Arrangement}'. The arrangements are: {string.Join(", ", Enum.GetValues<ReportArrangement>().Select(Name))}.");
        }

        return kind is null || grain is null || compare is null || arrangement is null ? null : new TileView
        {
            Kind = kind,
            Date = string.Equals(view.Date, AssistantView.AllDates, StringComparison.OrdinalIgnoreCase) ? ReportContext.AllDates : string.IsNullOrEmpty(view.Date) ? null : view.Date,
            Measures = [.. view.Measures ?? []],
            GroupBy = [.. view.GroupBy ?? []],
            SplitBy = view.SplitBy,
            Arrangement = arrangement.Value,
            Grain = grain.Value,
            TopN = view.TopN ?? (kind == ReportViewKind.Rows ? 50 : 10),
            Other = view.Other ?? false,
            SortBy = view.SortBy,
            SortDescending = view.SortDescending ?? true,
            Compare = compare.Value,
            Target = compare == ReportComparison.Target ? view.Target : null,
        };
    }

    /// <summary>Gives a stored tile as an assistant reads it. A view or settings that can't be read are left out.</summary>
    /// <param name="tile">The stored tile.</param>
    /// <returns>The tile.</returns>
    public AssistantTile ToAssistant(StoredTile tile)
    {
        // Read through the settings classes, so settings they no longer have are gone, as they are when the tile loads.
        JsonElement? json = null;
        if (!string.IsNullOrWhiteSpace(tile.Properties) && registry.FindComponent(tile.ComponentIdentifier) is { SettingsTypes.Count: > 0 } component
            && TileSettings.TryRead(tile.Properties, component, out var stored))
        {
            json = JsonElement.Parse(TileSettingsJson.Write(stored.All)!);
        }

        return new AssistantTile
        {
            Component = tile.ComponentIdentifier,
            Title = tile.Title,
            Description = tile.Description,
            X = tile.Placement.X,
            Y = tile.Placement.Y,
            Width = tile.Placement.Width,
            Height = tile.Placement.Height,
            View = ReportViews.TryRead(tile.View, out var view) && view!.Kind is { } kind
                ? new AssistantView
                {
                    Kind = Name(kind),
                    Date = view.Date == ReportContext.AllDates ? AssistantView.AllDates : view.Date,
                    Measures = view.Measures ?? [],
                    GroupBy = view.GroupBy ?? [],
                    SplitBy = view.SplitBy,
                    Arrangement = Name(view.Arrangement),
                    Grain = Name(view.Grain),
                    TopN = view.TopN,
                    Other = view.Other,
                    SortBy = view.SortBy,
                    SortDescending = view.SortDescending,
                    Compare = Name(view.Compare),
                    Target = view.Target,
                }
                : null,
            Settings = json,
            Filters = FilterRules.Read(tile.Filters) is { Count: > 0 } rules
                ? rules.ToDictionary(rule => rule.Key, rule => new AssistantTileFilter { Mode = Name(rule.Value.Mode), Values = rule.Value.Values })
                : null,
        };
    }

    /// <summary>Gives the name an assistant knows an enum value by.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>Its name in camel case.</returns>
    private static string Name<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    /// <summary>Finds an enum value by its name, ignoring case; a number is no name.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="name">The name.</param>
    /// <returns>The value, or null when there is none.</returns>
    private static T? Parse<T>(string? name)
        where T : struct, Enum =>
        Enum.GetValues<T>().Where(value => string.Equals(value.ToString(), name, StringComparison.OrdinalIgnoreCase)).Cast<T?>().FirstOrDefault();
}
