using System.Globalization;

using CMS.Membership;

using Kentico.Xperience.Admin.Base;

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

/// <summary>Members by the day they registered. It has no detail rows, so it shows nobody's name or email address.</summary>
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
            labels: enabled => ReportingText.Get(Convert.ToBoolean(enabled, CultureInfo.InvariantCulture) ? "sources.members.enabled" : "sources.members.notenabled"))
        .Dimension("SignIn", "{$xperiencecommunity.reporting.sources.members.signin$}", $"ISNULL(m.{nameof(MemberInfo.MemberIsExternal)}, 0)",
            labels: external => ReportingText.Get(Convert.ToBoolean(external, CultureInfo.InvariantCulture) ? "sources.members.outsideaccount" : "sources.members.ownaccount"))
        .Count("NewMembers", "{$xperiencecommunity.reporting.sources.members.newmembers$}");
}
