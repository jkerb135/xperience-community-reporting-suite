#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start marketing-team-filter-registration
[assembly: RegisterReportFilter<MarketingTeamFilter>(MarketingTeams.TeamFilter, "Marketing team")]
// docs:end marketing-team-filter-registration

namespace DancingGoat.Reporting.Docs;

// docs:start marketing-team-filters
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
