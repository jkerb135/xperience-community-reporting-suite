namespace XperienceCommunity.Reporting;

/// <summary>A data source over rows your code loads, whose tiles have no settings of their own. See <see cref="RowReportDataSource{TRow, TSettings}"/>.</summary>
/// <typeparam name="TRow">The class of a row, such as an Info object, a content type's class or your own record.</typeparam>
public abstract class RowReportDataSource<TRow> : RowReportDataSource<TRow, NoReportSettings>
{
}
