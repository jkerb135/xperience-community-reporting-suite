using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<MembersSource>(
    MembersSource.Identifier,
    "Members",
    Description = "People who registered on your site, by day, status and how they sign in.",
    IconName = Icons.User,
    Permission = ReportingPermissions.MarketingData,
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Members by the day they registered. It has no detail rows, so it shows nobody's name or email address.</summary>
internal sealed class MembersSource : SqlReportDataSource<MembersSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Members";

    /// <summary>Declares the registration date, the status, the way of signing in and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("CMS_Member m")
        .TimeDimension("Created", "Registered", $"m.{nameof(MemberInfo.MemberCreated)}")
        .Dimension("Status", "Status", $"CASE WHEN m.{nameof(MemberInfo.MemberEnabled)} = 1 THEN 'Enabled' ELSE 'Not enabled' END")
        .Dimension("SignIn", "Sign-in", $"CASE WHEN m.{nameof(MemberInfo.MemberIsExternal)} = 1 THEN 'Outside account' ELSE 'Own account' END")
        .Measure("NewMembers", "New members", "COUNT(*)", ReportFormat.Number);
}

/// <summary>The settings of the Members data source, which has none.</summary>
public sealed class MembersSettings : IReportSettings
{
}
