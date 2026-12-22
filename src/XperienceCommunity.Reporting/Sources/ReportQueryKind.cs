namespace XperienceCommunity.Reporting;

/// <summary>What a <see cref="ReportQuery"/> asks a data source for.</summary>
public enum ReportQueryKind
{
    /// <summary>Measures, grouped by 0 to 2 fields.</summary>
    Aggregate,

    /// <summary>Detail rows with the source's row columns.</summary>
    Rows,
}
