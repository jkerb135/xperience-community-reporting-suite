using CMS.DataEngine;
using CMS.Globalization;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportFilter<StateFilter>(ReportingFilters.State, "{$xperiencecommunity.reporting.filters.state.displayname$}")]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Narrows tiles to contacts of one or more states. Derive from it to limit what a person may see.</summary>
/// <param name="states">Reads states.</param>
public class StateFilter(IInfoProvider<StateInfo> states) : ReportFilter
{
    /// <summary>Gives one choice per state. Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The choices by display name; each value is the state's code name, which is the same in every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await states.Get()
                .Columns(nameof(StateInfo.StateName), nameof(StateInfo.StateDisplayName))
                .OrderBy(nameof(StateInfo.StateDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(state => new ReportFilterOption(state.StateName, state.StateDisplayName))];
}
