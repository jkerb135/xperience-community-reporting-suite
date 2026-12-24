namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated system dashboard registration.</summary>
/// <param name="CodeName">The dashboard's code name as registered.</param>
/// <param name="DashboardType">The concrete <see cref="SystemDashboard"/> type, resolved from dependency injection.</param>
internal sealed record SystemDashboardRegistration(string CodeName, Type DashboardType);
