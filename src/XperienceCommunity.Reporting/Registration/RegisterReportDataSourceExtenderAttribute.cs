using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers an extender of an SQL data source, one of the library, of another package or your own. Put it on an assembly marked
/// <c>[assembly: AssemblyDiscoverable]</c>. A data source can have several extenders.
/// </summary>
/// <typeparam name="TExtender">The extender: a concrete <see cref="SqlReportDataSourceExtender"/>.</typeparam>
/// <param name="identifier">Unique identifier among extenders, a valid code name, for example <c>Acme.ContactIndustry</c>.</param>
/// <param name="dataSourceIdentifier">The identifier of the data source to extend, for example <c>XperienceReporting.Contacts</c>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportDataSourceExtenderAttribute<TExtender>(string identifier, string dataSourceIdentifier) : Attribute, IReportDataSourceExtenderAttribute
    where TExtender : SqlReportDataSourceExtender
{
    /// <summary>Gets the extender's unique identifier.</summary>
    public string Identifier { get; } = identifier;

    /// <summary>Gets the identifier of the data source it extends.</summary>
    public string DataSourceIdentifier { get; } = dataSourceIdentifier;

    /// <summary>
    /// Gets or sets the identifiers of registered filters the data source's tiles follow because of this extender, besides those it already
    /// reads. Apply each with <c>FilterBy</c>, or in the extender's conditions.
    /// </summary>
    public string[] Filters { get; set; } = [];

    /// <summary>Gets or sets when it runs among the data source's extenders: lower first, then by identifier. An extender can use the joins of those before it.</summary>
    public int Order { get; set; }

    /// <inheritdoc />
    Type IReportDataSourceExtenderAttribute.ExtenderType => typeof(TExtender);
}
