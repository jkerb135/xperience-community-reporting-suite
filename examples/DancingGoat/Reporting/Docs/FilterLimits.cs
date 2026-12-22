#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.Globalization;
using CMS.Membership;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

// docs:start country-limit-registration
[assembly: RegisterReportFilter<TeamCountryFilter>(ReportingFilters.Country, "Country")]
// docs:end country-limit-registration

namespace DancingGoat.Reporting.Docs;

// docs:start country-limit
/// <summary>The library's Country filter, with a limit: people in the German team see only Germany. It replaces the library's filter.</summary>
/// <param name="countries">Reads countries.</param>
/// <param name="roles">Reads the administration's roles.</param>
/// <param name="userRoles">Reads which users have a role.</param>
public sealed class TeamCountryFilter(IInfoProvider<CountryInfo> countries, IInfoProvider<RoleInfo> roles, IInfoProvider<UserRoleInfo> userRoles)
    : CountryFilter(countries)
{
    /// <summary>The code name of the role whose members see only Germany. The example site has no such role until you add one.</summary>
    private const string GermanTeam = "GermanTeam";

    /// <summary>Limits the members of the role to Germany. Reads the database.</summary>
    /// <param name="context">Whom the limit is for.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The ID of Germany for members of the role; null, no limit, for everyone else.</returns>
    public override async Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken)
    {
        var memberships = await userRoles.Get()
            .WhereEquals(nameof(UserRoleInfo.UserID), context.UserId)
            .WhereIn(nameof(UserRoleInfo.RoleID), roles.Get().WhereEquals(nameof(RoleInfo.RoleName), GermanTeam).Column(nameof(RoleInfo.RoleID)))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        if (!memberships.Any())
        {
            return null;
        }

        return [.. (await countries.Get()
                .WhereEquals(nameof(CountryInfo.CountryName), "Germany")
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(country => country.CountryID.ToString(CultureInfo.InvariantCulture))];
    }
}
// docs:end country-limit
