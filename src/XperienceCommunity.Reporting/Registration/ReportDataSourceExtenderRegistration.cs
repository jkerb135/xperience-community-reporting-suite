namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated extender of a data source.</summary>
/// <param name="Identifier">The identifier as registered.</param>
/// <param name="ExtenderType">The concrete <see cref="SqlReportDataSourceExtender"/> type, resolved from dependency injection.</param>
/// <param name="Filters">The filters the data source's tiles follow only because of it.</param>
/// <param name="SettingsType">Its settings type; null when it has none.</param>
internal sealed record ReportDataSourceExtenderRegistration(string Identifier, Type ExtenderType, IReadOnlyList<ReportFilterRegistration> Filters, Type? SettingsType);
