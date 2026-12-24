using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Reads the filters a dashboard offers: those that reach at least one of the tiles a person sees, less those the dashboard hides and the view doesn't
/// lock. Also those a single tile reads, for its properties.
/// </summary>
/// <param name="dashboards">Reads which filters the dashboard hides and which were added to it.</param>
/// <param name="registry">Tells which filters still exist.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="choices">Reads the options a person may choose.</param>
/// <param name="options">The time the choices of all added filters may take together.</param>
internal sealed class DashboardFilters(ITileStore dashboards, ReportRegistry registry, TileFilters tileFilters, FilterChoices choices,
    IOptions<ReportingOptions> options)
{
    /// <summary>Lists each filter once, in the order the tiles read them, with the options the person may choose.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="tiles">The tiles the person sees.</param>
    /// <param name="viewer">The person. A filter may offer them fewer options, by the workspaces they may view.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="view">The view the person sees, whose rules the filters get; null for the whole dashboard, or to leave the rules out.</param>
    /// <param name="withHidden">Whether to list the filters the dashboard hides, marked, and those every tile ignores too, for someone who sets the rules of a view.</param>
    /// <returns>The filters with their choices, without "All".</returns>
    public async Task<IReadOnlyList<DashboardFilter>> List(int dashboardId, IEnumerable<StoredTile> tiles, ReportViewer viewer,
        CancellationToken cancellationToken, StoredView? view = null, bool withHidden = false)
    {
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        // One limit for all filters, so that several slow ones don't hold up the page one after another.
        using var timeout = new CancellationTokenSource(options.Value.TileTimeout);
        var context = viewer.FilterContext.Until(timeout.Token);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tiles
            // A lock reaches also the tiles that ignore the filter, so whoever sets the rules of a view gets those filters too.
            .SelectMany(tile => withHidden ? tileFilters.Of(tile, dashboard) : tileFilters.Reaching(tile, dashboard, view))
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            // A lock narrows the numbers also when the dashboard hides the filter, so people are told.
            .Where(filter => withHidden || dashboard?.Hides(filter.Identifier) != true || view?.FindFilter(filter.Identifier)?.Mode == ViewFilterMode.Locked))
        {
            var rule = view?.FindFilter(filter.Identifier);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken),
                rule is null ? null : new DashboardFilterRule(rule.Mode == ViewFilterMode.Locked, await choices.Name(filter, rule.Values, context, cancellationToken)),
                dashboard?.Hides(filter.Identifier) == true));
        }

        // A view can still set a filter that no longer exists, for example because the extender that offered it was removed. It narrows
        // nothing then, so people are told instead of taking the numbers for filtered ones.
        foreach (var (gone, rule) in view?.Filters.Where(rule => registry.FindFilter(rule.Key, dashboard) is null) ?? [])
        {
            filters.Add(new DashboardFilter(gone, ReportingText.Get("filters.removed", registry.FindOfferedFilter(gone)?.DisplayName ?? gone), [],
                new DashboardFilterRule(rule.Mode == ViewFilterMode.Locked, [.. rule.Values.Select(value => new ReportFilterOption(value, FilterChoices.GoneLabel))]),
                dashboard?.Hides(gone) == true));
        }

        return filters;
    }

    /// <summary>Lists the filters a tile reads, for someone who sets what it does with them.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="person">The person, whose options are listed.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters, in the order they are declared. The rule of each names the values the tile always uses.</returns>
    public async Task<IReadOnlyList<DashboardFilter>> ListFor(StoredTile tile, ReportFilterContext person, CancellationToken cancellationToken)
    {
        // One limit for all filters, so that several slow ones don't hold up the page one after another.
        using var timeout = new CancellationTokenSource(options.Value.TileTimeout);
        var context = person.Until(timeout.Token);
        var filters = new List<DashboardFilter>();
        foreach (var filter in tileFilters.Of(tile, await dashboards.FindDashboard(tile.DashboardId, cancellationToken)))
        {
            // The person may not be offered a value the tile has, but gets its name when they may see its data, as on the tile. The browser shows
            // any other as it is stored.
            var named = (await choices.Name(filter, tile.FindFilter(filter.Identifier)?.Values ?? [], context, cancellationToken)).Where(option => option.Label != FilterChoices.GoneLabel);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, await choices.List(filter, context, cancellationToken), new DashboardFilterRule(false, [.. named])));
        }

        return filters;
    }
}
