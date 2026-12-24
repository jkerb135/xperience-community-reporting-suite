namespace XperienceCommunity.Reporting.Views;

/// <summary>How a data source tile shows its data.</summary>
internal enum ReportViewKind
{
    /// <summary>One measure as a big number, optionally compared with the previous period.</summary>
    Number,

    /// <summary>Measures by time bucket as lines, or one measure split into the top 5 groups and "Other".</summary>
    Line,

    /// <summary>One measure by one field as horizontal bars: top N with optional "Other", or every period of a date in order. Each can be split into the top 5 groups of a dimension and "Other".</summary>
    Bar,

    /// <summary>The same as <see cref="Bar"/> as vertical columns.</summary>
    Column,

    /// <summary>One measure by one field as a donut, top N with optional "Other".</summary>
    Donut,

    /// <summary>One measure by a dimension that holds countries, as a shaded world map of every country.</summary>
    Map,

    /// <summary>Measures grouped by 0 to 2 fields as a table.</summary>
    Table,

    /// <summary>The source's detail rows as a table.</summary>
    Rows,
}
