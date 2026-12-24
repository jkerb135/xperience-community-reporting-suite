namespace XperienceCommunity.Reporting.Registration;

/// <summary>Reads a <see cref="RegisterSystemDashboardAttribute{TDashboard}"/> without its type argument.</summary>
internal interface ISystemDashboardAttribute
{
    /// <summary>Gets the dashboard's code name.</summary>
    public string CodeName { get; }

    /// <summary>Gets the class that defines the dashboard.</summary>
    public Type DashboardType { get; }
}
