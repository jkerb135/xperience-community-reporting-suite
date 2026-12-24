#nullable enable

using CMS.Globalization;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start marketing-team-registration
[assembly: RegisterReportDataSourceExtender<ContactTeamExtender>("DancingGoat.ContactTeam", "XperienceReporting.Contacts",
    Filters = [MarketingTeams.TeamFilter])]
[assembly: RegisterReportDataSourceExtender<ActivityTeamExtender>("DancingGoat.ActivityTeam", "XperienceReporting.Activities",
    Filters = [MarketingTeams.TeamFilter])]
// docs:end marketing-team-registration

namespace DancingGoat.Reporting.Docs;

// docs:start marketing-team-fields
/// <summary>What the Contacts and Activities data sources get in common: the marketing team that looks after the contact.</summary>
internal static class MarketingTeams
{
    /// <summary>The identifier of the filter for the marketing team.</summary>
    public const string TeamFilter = "DancingGoat.MarketingTeam";

    /// <summary>The team for Pennsylvania, Ohio and Virginia.</summary>
    public const string UsaEast = "USA - PA, OH, VA";

    /// <summary>Everyone else, also contacts without a state.</summary>
    public const string Other = "Other";

    /// <summary>Offers the team to group by, to filter by and to read in the records.</summary>
    /// <param name="source">A data source that reads <see cref="StateInfo"/>.</param>
    /// <returns>The builder.</returns>
    public static SqlReportDataSourceBuilder WithTeam(this SqlReportDataSourceBuilder source)
    {
        string state = source.Columns.Of<StateInfo>(info => info.StateName);
        string team = $"CASE WHEN {state} IN ('Pennsylvania', 'Ohio', 'Virginia') THEN '{UsaEast}' ELSE '{Other}' END";
        return source
            .Dimension("MarketingTeam", "Marketing team", team)
            .LinksTo(TeamFilter, team)
            .FilterBy(TeamFilter, team)
            .RowColumn("DancingGoatTeam", "Marketing team", team);
    }
}
// docs:end marketing-team-fields

// docs:start marketing-team-extenders
/// <summary>Adds the marketing team to Contacts tiles.</summary>
public sealed class ContactTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the field, the filter and the record column.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source.WithTeam();
}

/// <summary>Adds the marketing team of an activity's contact to Activities tiles.</summary>
public sealed class ActivityTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the field, the filter and the record column.</summary>
    /// <param name="source">The Activities data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source.WithTeam();
}
// docs:end marketing-team-extenders
