namespace XperienceCommunity.Reporting.Registration;

/// <summary>Reads <see cref="ReportAvailability"/>.</summary>
internal static class ReportAvailabilityExtensions
{
    /// <summary>Tells whether something works with the site's contact model.</summary>
    /// <param name="availability">Which contact model it works with.</param>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <returns>True when it does.</returns>
    public static bool Includes(this ReportAvailability availability, bool customerDataPlatform) => availability switch
    {
        ReportAvailability.WithoutCustomerDataPlatform => !customerDataPlatform,
        ReportAvailability.WithCustomerDataPlatform => customerDataPlatform,
        ReportAvailability.Always or _ => true,
    };
}
