using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Reads the filters of a dashboard's page: those that reach at least one of the tiles a person sees, less those nobody can filter the dashboard or the
/// view by and the view doesn't lock. Also those a single tile reads, for its properties.
/// </summary>
/// <param name="registry">Tells which filters still exist.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="choices">Reads the options a person may choose.</param>
/// <param name="options">The time the choices of all filters may take together.</param>
internal sealed class DashboardFilters(ReportRegistry registry, TileFilters tileFilters, FilterChoices choices,
    IOptions<ReportingOptions> options)
{
    /// <summary>Lists each filter once, with the options the person may choose: in the order of the dashboard's list, then the others in the order the tiles read them.</summary>
    /// <param name="dashboard">The dashboard, with the filters it has; null when it is gone.</param>
    /// <param name="tiles">The tiles the person sees.</param>
    /// <param name="viewer">The person. A filter may offer them fewer options, by the workspaces they may view.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="view">The view the person sees, whose rules the filters get; null for the whole dashboard, whose filters get the values it opens with.</param>
    /// <param name="ruled">
    /// For someone who sets the rules of views, the views: also lists the filters the dashboard doesn't have, marked, those every tile ignores, and those the
    /// views have a rule for that no tile reads anymore or that no longer exist. Null for a reader.
    /// </param>
    /// <returns>The filters with their choices, without "All". One that only a click on a chart item sets comes without choices, which saves reading them.</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(StoredDashboard? dashboard, IEnumerable<StoredTile> tiles, ReportViewer viewer,
        CancellationToken cancellationToken, StoredView? view = null, IReadOnlyList<StoredView>? ruled = null)
    {
        // One limit for all filters, so that several slow ones don't hold up the page one after another.
        using var timeout = new CancellationTokenSource(options.Value.TileTimeout);
        var context = viewer.FilterContext.Until(timeout.Token);
        var filters = new List<DashboardFilter>();
        var order = (dashboard?.Filters ?? []).Select((filter, index) => (filter, index)).DistinctBy(item => item.filter, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(item => item.filter, item => item.index, StringComparer.OrdinalIgnoreCase);
        foreach (var filter in tiles
            // A lock reaches also the tiles that ignore the filter, so whoever sets the rules of a view gets those filters too.
            .SelectMany(tile => ruled is null ? tileFilters.Reaching(tile, dashboard, view)
                : tileFilters.Settable(tile, dashboard, filter => ruled.Any(item => item.FindFilter(filter) is not null)))

            // A rule can outlast the tiles that read its filter. It must stay listed, or nobody could take it out.
            .Concat((ruled ?? []).SelectMany(item => item.Filters.Keys).Select(filter => registry.FindFilter(filter, dashboard)).OfType<ReportFilterRegistration>())
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            // A lock narrows the numbers also when the dashboard doesn't have the filter, so people are told.
            .Where(filter => ruled is not null || FilterRules.Follows(filter.Identifier, dashboard, view) || view?.FindFilter(filter.Identifier)?.Mode == ViewFilterMode.Locked)
            .OrderBy(filter => order.GetValueOrDefault(filter.Identifier, int.MaxValue)))
        {
            var rule = FilterRules.Find(filter.Identifier, dashboard, view);
            bool byItemOnly = ruled is null && rule is null && dashboard?.Has(filter.Identifier) == false;
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, byItemOnly ? [] : await choices.List(filter, context, cancellationToken),
                rule is null ? null : new DashboardFilterRule(rule.Mode == ViewFilterMode.Locked, await choices.Name(filter, rule.Values, context, cancellationToken), view?.FindFilter(filter.Identifier) is null),
                dashboard?.Follows(filter.Identifier) == false, byItemOnly, dashboard?.FindValues(filter.Identifier) is not null));
        }

        // A view or the dashboard can still set a filter that no longer exists, for example because the extender that offered it was removed. It narrows
        // nothing then, so people are told instead of taking the numbers for filtered ones.
        var opensWith = ruled is null ? (dashboard?.FilterValues ?? FilterList.NoValues).Select(item => KeyValuePair.Create(item.Key, new ViewFilterRule(ViewFilterMode.Preset, item.Value))) : [];
        foreach (var (gone, rule) in (ruled ?? (view is null ? [] : [view])).SelectMany(item => item.Filters).Concat(opensWith).DistinctBy(rule => rule.Key, StringComparer.OrdinalIgnoreCase)
            .Where(rule => registry.FindFilter(rule.Key, dashboard) is null && (ruled is not null || rule.Value.Values.Count > 0)))
        {
            filters.Add(new DashboardFilter(gone, ReportingText.Get("filters.removed", registry.FindOfferedFilter(gone)?.DisplayName ?? gone), [],
                ruled is not null ? null : new DashboardFilterRule(rule.Mode == ViewFilterMode.Locked, [.. rule.Values.Select(value => new ReportFilterOption(value, FilterChoices.GoneLabel))], view?.FindFilter(gone) is null),
                dashboard?.Follows(gone) == false));
        }

        return filters;
    }

    /// <summary>Reads the choices of one filter, for someone who sets the values the dashboard opens with.</summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="dashboard">The dashboard, with the values it opens with.</param>
    /// <param name="person">The person, whose options are listed.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filter; null when it doesn't exist.</returns>
    public async Task<DashboardFilter?> Find(string identifier, StoredDashboard dashboard, ReportFilterContext person, CancellationToken cancellationToken)
    {
        if (registry.FindFilter(identifier, dashboard) is not { } filter)
        {
            return null;
        }

        using var timeout = new CancellationTokenSource(options.Value.TileTimeout);
        var context = person.Until(timeout.Token);
        return new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken),
            dashboard.FindValues(identifier) is { } values ? new DashboardFilterRule(false, await choices.Name(filter, values, context, cancellationToken), true) : null);
    }

    /// <summary>Lists the filters a tile reads that people can filter the dashboard by or that have a rule, for someone who sets what it does with them.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">Its dashboard, with the filters it has; null when it is gone.</param>
    /// <param name="person">The person, whose options are listed.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters, in the order they are declared. The rule of each names the values the tile always uses.</returns>
    public async Task<IReadOnlyList<DashboardFilter>> ListFor(StoredTile tile, StoredDashboard? dashboard, ReportFilterContext person, CancellationToken cancellationToken)
    {
        // One limit for all filters, so that several slow ones don't hold up the page one after another.
        using var timeout = new CancellationTokenSource(options.Value.TileTimeout);
        var context = person.Until(timeout.Token);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tileFilters.Settable(tile, dashboard, filter => tile.FindFilter(filter) is not null))
        {
            // The person may not be offered a value the tile has, but gets its name when they may see its data, as on the tile. The browser shows
            // any other as it is stored.
            var named = (await choices.Name(filter, tile.FindFilter(filter.Identifier)?.Values ?? [], context, cancellationToken)).Where(option => option.Label != FilterChoices.GoneLabel);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken), new DashboardFilterRule(false, [.. named], false)));
        }

        return filters;
    }
}
