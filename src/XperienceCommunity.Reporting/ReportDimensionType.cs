namespace XperienceCommunity.Reporting;

/// <summary>The kind of values a dimension of a data source holds.</summary>
public enum ReportDimensionType
{
    /// <summary>Text values.</summary>
    Text,

    /// <summary>Numbers, for example IDs mapped to labels.</summary>
    Number,

    /// <summary>True or false, shown as "Yes" and "No" unless labels are given.</summary>
    Boolean,
}
