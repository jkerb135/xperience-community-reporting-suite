namespace XperienceCommunity.Reporting.Registration;

/// <summary>Reads a <see cref="RegisterReportDataSourceExtenderAttribute{TExtender}"/> without its type argument.</summary>
internal interface IReportDataSourceExtenderAttribute
{
    /// <summary>Gets the extender's identifier.</summary>
    public string Identifier { get; }

    /// <summary>Gets the identifier of the data source it extends.</summary>
    public string DataSourceIdentifier { get; }

    /// <summary>Gets the identifiers of the filters it adds.</summary>
    public string[] Filters { get; }

    /// <summary>Gets its place among the data source's extenders.</summary>
    public int Order { get; }

    /// <summary>Gets the extender type.</summary>
    public Type ExtenderType { get; }
}
