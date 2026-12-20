using System.ComponentModel.DataAnnotations;

namespace XperienceCommunity.Reporting;

/// <summary>Limits of report tile loading, set through <c>AddXperienceReporting</c> and validated when the host starts.</summary>
public sealed class ReportingOptions
{
    /// <summary>Gets or sets how long one tile's load may run before the tile shows an error: 1 second to 5 minutes, 30 seconds by default.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:05:00", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public TimeSpan TileTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets or sets the most days a tile's date range may span, both ends included: 1 to 3,650, 366 by default.</summary>
    [Range(1, 3650)]
    public int MaxRangeDays { get; set; } = 366;
}
