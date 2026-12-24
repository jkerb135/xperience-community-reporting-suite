#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.Globalization;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start marketing-team-filter-registration
[assembly: RegisterReportFilter<StateFilter>(MarketingTeams.StateFilter, "State")]
[assembly: RegisterReportFilter<MarketingTeamFilter>(MarketingTeams.TeamFilter, "Marketing team")]
// docs:end marketing-team-filter-registration

namespace DancingGoat.Reporting.Docs;

// docs:start marketing-team-filters
/// <summary>Narrows tiles to contacts of one or more states.</summary>
/// <param name="states">Reads the states.</param>
public sealed class StateFilter(IInfoProvider<StateInfo> states) : ReportFilter
{
    /// <summary>Gives one choice per state; the library adds "All". Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The choices by name; each value is the state's code name, which is the same in every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await states.Get()
                .OrderBy(nameof(StateInfo.StateDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(state => new ReportFilterOption(state.StateName, state.StateDisplayName))];
}

/// <summary>Narrows tiles to contacts of one or more marketing teams.</summary>
public sealed class MarketingTeamFilter : ReportFilter
{
    /// <summary>Gives one choice per team; the library adds "All".</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The teams.</returns>
    public override Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportFilterOption>>([new(MarketingTeams.UsaEast, MarketingTeams.UsaEast), new(MarketingTeams.Other, MarketingTeams.Other)]);
}
// docs:end marketing-team-filters
