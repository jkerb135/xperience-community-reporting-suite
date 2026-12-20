namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated filter registration.</summary>
/// <param name="Identifier">The identifier as registered.</param>
/// <param name="DisplayName">The label of the drop-down.</param>
/// <param name="FilterType">The concrete <see cref="ReportFilter"/> type, resolved from dependency injection.</param>
internal sealed record ReportFilterRegistration(string Identifier, string DisplayName, Type FilterType);
