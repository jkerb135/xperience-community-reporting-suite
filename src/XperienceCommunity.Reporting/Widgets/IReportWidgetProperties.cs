namespace XperienceCommunity.Reporting;

/// <summary>
/// Marks the settings class of a <see cref="ReportWidget{TProperties}"/>. Decorate its properties with Kentico's editing component
/// attributes; a tile stores them as JSON, ignoring unknown fields when read and keeping the defaults of missing ones.
/// </summary>
public interface IReportWidgetProperties
{
}
