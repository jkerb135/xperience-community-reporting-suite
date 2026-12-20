namespace XperienceCommunity.Reporting.Registration;

/// <summary>Reads a <see cref="RegisterReportFilterAttribute{TFilter}"/> without its type argument.</summary>
internal interface IReportFilterAttribute
{
    /// <summary>Gets the filter's identifier.</summary>
    string Identifier { get; }

    /// <summary>Gets the label of the drop-down.</summary>
    string DisplayName { get; }

    /// <summary>Gets the filter type.</summary>
    Type FilterType { get; }
}
