namespace XperienceCommunity.Reporting.Results;

/// <summary>Turns the times Xperience stores, which are in the server's time zone without saying so, into moments that can be shown anywhere.</summary>
internal static class ServerTime
{
    /// <summary>Gives a stored time its offset.</summary>
    /// <param name="time">The time; one marked as UTC keeps that meaning.</param>
    /// <param name="serverZone">The server's time zone.</param>
    /// <returns>The moment; null for a time in the year 1, which Xperience uses for none.</returns>
    public static DateTimeOffset? WithOffset(this DateTime time, TimeZoneInfo serverZone) =>
        time.Year == 1 ? null
        : time.Kind == DateTimeKind.Utc ? new DateTimeOffset(time)
        : new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Unspecified), serverZone.GetUtcOffset(DateTime.SpecifyKind(time, DateTimeKind.Unspecified)));
}
