namespace XperienceCommunity.Reporting;

/// <summary>Which of Kentico's contact models a data source or widget works with.</summary>
public enum ReportAvailability
{
    /// <summary>Works with and without Customer Data Platform.</summary>
    Always,

    /// <summary>Works only while Customer Data Platform is off, for example for data Customer Data Platform doesn't record.</summary>
    WithoutCustomerDataPlatform,

    /// <summary>Works only while Customer Data Platform is on, for example for profile data.</summary>
    WithCustomerDataPlatform,
}
