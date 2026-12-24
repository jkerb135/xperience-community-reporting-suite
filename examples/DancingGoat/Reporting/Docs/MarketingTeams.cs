#nullable enable

using CMS.Activities;
using CMS.ContactManagement;
using CMS.Globalization;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start marketing-team-registration
[assembly: RegisterReportDataSourceExtender<ContactTeamExtender>("DancingGoat.ContactTeam", "XperienceReporting.Contacts",
    Filters = [MarketingTeams.StateFilter, MarketingTeams.TeamFilter])]
[assembly: RegisterReportDataSourceExtender<ActivityTeamExtender>("DancingGoat.ActivityTeam", "XperienceReporting.Activities",
    Filters = [MarketingTeams.StateFilter, MarketingTeams.TeamFilter])]
// docs:end marketing-team-registration

namespace DancingGoat.Reporting.Docs;

// docs:start marketing-team-fields
/// <summary>What the Contacts and Activities data sources get in common: the contact's state and the marketing team that looks after it.</summary>
internal static class MarketingTeams
{
    /// <summary>The identifier of the filter for the contact's state.</summary>
    public const string StateFilter = "DancingGoat.State";

    /// <summary>The identifier of the filter for the marketing team.</summary>
    public const string TeamFilter = "DancingGoat.MarketingTeam";

    /// <summary>The team for Pennsylvania, Ohio and Virginia.</summary>
    public const string UsaEast = "USA - PA, OH, VA";

    /// <summary>Everyone else, also contacts without a state.</summary>
    public const string Other = "Other";

    /// <summary>Joins the contact's state, and offers it and the team to group by, to filter by and to read in the records.</summary>
    /// <param name="source">A data source that reads <see cref="ContactInfo"/>.</param>
    /// <returns>The builder.</returns>
    public static SqlReportDataSourceBuilder WithStateAndTeam(this SqlReportDataSourceBuilder source)
    {
        source.LeftJoin<ContactInfo, StateInfo>("dancingGoatState", contact => contact.ContactStateID, state => state.StateID);
        string name = source.Columns.Of<StateInfo>(state => state.StateName);
        string team = $"CASE WHEN {name} IN ('Pennsylvania', 'Ohio', 'Virginia') THEN '{UsaEast}' ELSE '{Other}' END";
        return source
            .Dimension<StateInfo>("State", "State", state => state.StateDisplayName)
            .LinksTo(StateFilter, name)
            .FilterBy(StateFilter, name)
            .Dimension("MarketingTeam", "Marketing team", team)
            .LinksTo(TeamFilter, team)
            .FilterBy(TeamFilter, team)
            .RowColumn<StateInfo>("DancingGoatState", "State", state => state.StateDisplayName)
            .RowColumn("DancingGoatTeam", "Marketing team", team);
    }
}
// docs:end marketing-team-fields

// docs:start marketing-team-extenders
/// <summary>Adds the state and the marketing team to Contacts tiles.</summary>
public sealed class ContactTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the fields, filters and record columns.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source.WithStateAndTeam();
}

/// <summary>Adds the state and the marketing team of an activity's contact to Activities tiles.</summary>
public sealed class ActivityTeamExtender : SqlReportDataSourceExtender
{
    /// <summary>Joins the contact, which Activities doesn't offer, then adds the fields, filters and record columns.</summary>
    /// <param name="source">The Activities data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .LeftJoin<ActivityInfo, ContactInfo>("dancingGoatContact", activity => activity.ActivityContactID, contact => contact.ContactID)
        .WithStateAndTeam();
}
// docs:end marketing-team-extenders
