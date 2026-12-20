namespace XperienceCommunity.Reporting.Registration;

/// <summary>What a tile shows; stored as the tile's kind number.</summary>
internal enum ReportComponentKind
{
    /// <summary>A data source with a marketer-built view.</summary>
    DataSource = 0,

    /// <summary>A custom widget.</summary>
    Widget = 1,
}
