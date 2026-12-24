using System.Globalization;

using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<MembersSource>(
    MembersSource.Identifier,
    "{$xperiencecommunity.reporting.sources.members.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.members.description$}",
    IconName = Icons.User,
    Permission = ReportingPermissions.MarketingData,
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Members by the day they registered. Their names and email addresses are only for people who can open the Members application.</summary>
[RecordsPermission(MembersApplication.IDENTIFIER)]
internal sealed class MembersSource : SqlReportDataSource
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Members";

    /// <summary>Declares the registration date, the status, the way of signing in and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<MemberInfo>("m")
        .TimeDimension<MemberInfo>("Created", "{$xperiencecommunity.reporting.sources.members.registered$}", m => m.MemberCreated)
        .Dimension("Status", "{$xperiencecommunity.reporting.sources.members.status$}", $"ISNULL(m.{nameof(MemberInfo.MemberEnabled)}, 0)",
            labels: StatusName)
        .OffersFilter(ReportingFilters.MemberStatus, $"ISNULL(m.{nameof(MemberInfo.MemberEnabled)}, 0)", "{$xperiencecommunity.reporting.sources.members.statusfilter$}")
        .Dimension("SignIn", "{$xperiencecommunity.reporting.sources.members.signin$}", $"ISNULL(m.{nameof(MemberInfo.MemberIsExternal)}, 0)",
            labels: SignInName)
        .OffersFilter(ReportingFilters.MemberSignIn, $"ISNULL(m.{nameof(MemberInfo.MemberIsExternal)}, 0)", "{$xperiencecommunity.reporting.sources.members.signinfilter$}")
        .Count("NewMembers", "{$xperiencecommunity.reporting.sources.members.newmembers$}")
        .RecordsOnly();

    /// <summary>Gives the columns of a member, for those who may list them.</summary>
    /// <param name="settings">Not used: there are none.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(NoReportSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(MemberInfo.MemberCreated), "{$xperiencecommunity.reporting.sources.members.registered$}", ReportFormat.Text),
            new(nameof(MemberInfo.MemberName), "{$xperiencecommunity.reporting.sources.members.name$}", ReportFormat.Text),
            new(nameof(MemberInfo.MemberEmail), "{$xperiencecommunity.reporting.sources.members.email$}", ReportFormat.Text),
            new(nameof(MemberInfo.MemberEnabled), "{$xperiencecommunity.reporting.sources.members.status$}", ReportFormat.Text) { Labels = StatusName },
            new(nameof(MemberInfo.MemberIsExternal), "{$xperiencecommunity.reporting.sources.members.signin$}", ReportFormat.Text) { Labels = SignInName },
        ]);

    /// <summary>Names a member's status.</summary>
    /// <param name="enabled">Whether the member is enabled.</param>
    /// <returns>The name.</returns>
    private static string StatusName(object enabled) =>
        ReportingText.Get(Convert.ToBoolean(enabled, CultureInfo.InvariantCulture) ? "sources.members.enabled" : "sources.members.notenabled");

    /// <summary>Names how a member signs in.</summary>
    /// <param name="external">Whether with an account from outside.</param>
    /// <returns>The name.</returns>
    private static string SignInName(object external) =>
        ReportingText.Get(Convert.ToBoolean(external, CultureInfo.InvariantCulture) ? "sources.members.outsideaccount" : "sources.members.ownaccount");
}
