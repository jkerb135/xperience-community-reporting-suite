using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a data source under an identifier, so admin users can build dashboard tiles from what it describes. Its
/// <see cref="ReportDataSource.Describe"/> runs once at startup, and an invalid description stops the host with the other registration problems.
/// </summary>
/// <typeparam name="TSource">The data source: a concrete <see cref="ReportDataSource"/>, <see cref="ReportDataSource{TSettings}"/> or <see cref="SqlReportDataSource{TSettings}"/>.</typeparam>
/// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.FormSubmissions</c>. Tiles store it.</param>
/// <param name="displayName">Name shown in the picker, and the title of a new tile.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportDataSourceAttribute<TSource>(string identifier, string displayName) : RegisterReportComponentAttribute(identifier, displayName)
    where TSource : ReportDataSource
{
    /// <inheritdoc />
    internal override ReportComponentKind Kind => ReportComponentKind.DataSource;

    /// <inheritdoc />
    internal override Type ComponentType => typeof(TSource);
}
