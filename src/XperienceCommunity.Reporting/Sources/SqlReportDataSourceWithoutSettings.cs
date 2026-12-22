namespace XperienceCommunity.Reporting;

/// <summary>An SQL data source whose tiles have no settings of their own. See <see cref="SqlReportDataSource{TSettings}"/>.</summary>
public abstract class SqlReportDataSource : SqlReportDataSource<NoReportSettings>
{
}
