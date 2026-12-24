using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Reads what a person may choose in a filter, and which of its values they are limited to. Asks a filter once per request and person, because it may
/// ask a service that is slow; never longer, because a person's access can change.
/// </summary>
/// <param name="services">Creates the filters.</param>
internal sealed class FilterChoices(IServiceProvider services)
{
    /// <summary>Names a value the filter no longer has.</summary>
    public static string GoneLabel => ReportingText.Get("filters.gone");

    private readonly Dictionary<(ReportFilterRegistration Filter, int UserId), IReadOnlyList<string>?> knownLimits = [];
    private readonly Dictionary<(ReportFilterRegistration Filter, int UserId, bool WithAll, IReadOnlyList<StoredTile>? EditedTiles), IReadOnlyList<ReportFilterOption>> knownOptions = [];
    private readonly Dictionary<(ReportFilterRegistration Filter, string Values), IReadOnlyList<ReportWorkspace>> knownWorkspaces = [];

    /// <summary>Lists the options a person may choose: those the filter offers them, less the values they may not see.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The options in display order, without "All".</returns>
    public async Task<IReadOnlyList<ReportFilterOption>> List(ReportFilterRegistration filter, ReportFilterContext context, CancellationToken cancellationToken)
    {
        var allowed = await FindAllowed(filter, context, cancellationToken);
        var options = await ReadOptions(filter, context, withAll: false, cancellationToken);
        return allowed is null ? options : [.. options.Where(option => allowed.Contains(option.Value))];
    }

    /// <summary>Finds the values a person is limited to.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The values, sorted and once each; empty when they may see none, null when they aren't limited.</returns>
    public Task<IReadOnlyList<string>?> FindAllowed(ReportFilterRegistration filter, ReportFilterContext context, CancellationToken cancellationToken) =>
        knownLimits.GetOrRead((filter, context.UserId), async () =>
            await Create(filter).GetAllowedValues(context, cancellationToken) is { } allowed ? InOrder(allowed) : null);

    /// <summary>
    /// Names the values a view sets, less those the person may not see. Also names one the filter doesn't offer them, such as a form of a
    /// workspace they can't view, because the view shows them its data.
    /// </summary>
    /// <param name="filter">The filter.</param>
    /// <param name="values">The values.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The values with their labels; empty when the person may see none.</returns>
    public async Task<IReadOnlyList<ReportFilterOption>> Name(ReportFilterRegistration filter, IReadOnlyList<string> values, ReportFilterContext context,
        CancellationToken cancellationToken)
    {
        var allowed = await FindAllowed(filter, context, cancellationToken);
        var options = await ReadOptions(filter, context, withAll: true, cancellationToken);
        return [.. values
            .Where(value => allowed?.Contains(value) != false)
            .Select(value => options.FirstOrDefault(option => option.Value == value) ?? new ReportFilterOption(value, GoneLabel))];
    }

    /// <summary>Says why a person can't store values in a rule of a view or a tile.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="values">The values.</param>
    /// <param name="stored">The values the rule already has, which stay even when the person isn't offered them.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The message when one of the values is neither offered nor stored; null when all are.</returns>
    public async Task<string?> FindProblem(ReportFilterRegistration filter, IReadOnlyList<string> values, IReadOnlyList<string>? stored, ReportFilterContext context,
        CancellationToken cancellationToken) =>
        values.Except((await List(filter, context, cancellationToken)).Select(option => option.Value).Concat(stored ?? []), StringComparer.Ordinal).Any()
            ? GoneMessage(filter.DisplayName)
            : null;

    /// <summary>Names the workspaces and channels the data of some of a filter's values belongs to.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="values">The values.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces and channels; none when the filter doesn't say.</returns>
    public Task<IReadOnlyList<ReportWorkspace>> FindWorkspaces(ReportFilterRegistration filter, IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        knownWorkspaces.GetOrRead((filter, string.Join('\n', InOrder(values))), () => Create(filter).GetWorkspaces(values, cancellationToken));

    /// <summary>Refuses a value the filter doesn't offer the person.</summary>
    /// <param name="filterName">The filter's display name.</param>
    /// <returns>The message.</returns>
    public static string GoneMessage(string filterName) => ReportingText.Get("filters.valuegone", filterName);

    /// <summary>Says which values a tile always uses, for the filters it has fixed values for.</summary>
    /// <param name="read">The filters the tile reads.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="view">The view it is on, whose locks can leave fewer values; null for the whole dashboard.</param>
    /// <param name="context">The person, who is told only the values they may see.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>A text such as "Always filtered by Country: Germany" by filter identifier.</returns>
    public async Task<IReadOnlyDictionary<string, string>> DescribeFixed(IEnumerable<ReportFilterRegistration> read, StoredTile tile, StoredView? view, ReportFilterContext context,
        CancellationToken cancellationToken)
    {
        var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var filter in read.Where(filter => tile.FindFilter(filter.Identifier)?.Mode == TileFilterMode.Fixed))
        {
            var values = FilterRules.Apply(filter.Identifier, new Dictionary<string, IReadOnlyList<string>>(), null, view, tile).Values ?? [];
            var names = (await Name(filter, values, context, cancellationToken)).Select(option => option.Label);
            texts[filter.Identifier] = ReportingText.Get("filters.always", filter.DisplayName, string.Join(", ", names.DefaultIfEmpty(ReportingText.Get("filters.noneavailable.inline"))));
        }

        return texts;
    }

    /// <summary>Sorts values and keeps each once, so the same choice always finds the same cached result.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The sorted values.</returns>
    public static IReadOnlyList<string> InOrder(IEnumerable<string> values) => [.. values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Reads a filter's options.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="context">The person.</param>
    /// <param name="withAll">Whether to read them as someone who may view every workspace, to name values and never to offer them.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The options in display order.</returns>
    private Task<IReadOnlyList<ReportFilterOption>> ReadOptions(ReportFilterRegistration filter, ReportFilterContext context, bool withAll, CancellationToken cancellationToken) =>
        // The page of an editor reads the choices twice: for the saved dashboard and for the one they are editing.
        knownOptions.GetOrRead((filter, context.UserId, withAll, context.Viewer?.EditedTiles), () =>
            Create(filter).GetOptions(withAll ? new ReportFilterContext(context.UserId, _ => Task.FromResult(true)) { Viewer = context.Viewer, IsForNames = true, TimeUp = context.TimeUp } : context, cancellationToken));

    /// <summary>Creates a filter.</summary>
    /// <param name="filter">Its registration.</param>
    /// <returns>The filter, scoped to the request.</returns>
    private ReportFilter Create(ReportFilterRegistration filter) => filter.FilterType == typeof(FieldFilter)
        ? ActivatorUtilities.CreateInstance<FieldFilter>(services, filter)
        : (ReportFilter)services.GetRequiredService(filter.FilterType);
}
