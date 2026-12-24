namespace XperienceCommunity.Reporting.Views;

/// <summary>Maps days to the time buckets of a <see cref="ReportGrain"/>, in C# and in SQL.</summary>
internal static class ReportGrains
{
    /// <summary>Gives the first day of the bucket a day falls in.</summary>
    /// <param name="day">The day.</param>
    /// <param name="grain">The buckets.</param>
    /// <returns>The day itself, the Monday of its ISO week, or the first of its month.</returns>
    public static DateOnly BucketStart(DateOnly day, ReportGrain grain) => grain switch
    {
        ReportGrain.Day => day,

        // DayOfWeek counts from Sunday; ISO weeks start on Monday.
        ReportGrain.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
        ReportGrain.Month => new DateOnly(day.Year, day.Month, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(grain), grain.ToString(), null),
    };

    /// <summary>Gives the last day of a bucket.</summary>
    /// <param name="start">The bucket's first day.</param>
    /// <param name="grain">The buckets.</param>
    /// <returns>The day itself, the Sunday of its ISO week, or the last of its month.</returns>
    public static DateOnly BucketEnd(DateOnly start, ReportGrain grain) => grain switch
    {
        ReportGrain.Day => start,
        ReportGrain.Week => start.AddDays(6),
        ReportGrain.Month => start.AddMonths(1).AddDays(-1),
        _ => throw new ArgumentOutOfRangeException(nameof(grain), grain.ToString(), null),
    };

    /// <summary>Counts the buckets a range touches.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="grain">The buckets.</param>
    /// <returns>The number, with the first and last bucket also when the range has only a part of them.</returns>
    public static int Count(DateOnly from, DateOnly to, ReportGrain grain) =>
        Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(offset => BucketStart(from.AddDays(offset), grain)).Distinct().Count();

    /// <summary>Gives the SQL that turns a date expression into the first day of its bucket, matching <see cref="BucketStart"/>.</summary>
    /// <param name="sql">The developer's date or date-time expression.</param>
    /// <param name="grain">The buckets.</param>
    /// <returns>An expression of SQL type <c>date</c>.</returns>
    public static string Sql(string sql, ReportGrain grain) => grain switch
    {
        ReportGrain.Day => $"CAST(({sql}) AS date)",

        // 1 January 1900 was a Monday, so days since then modulo 7 count back to the ISO week's Monday whatever DATEFIRST is.
        ReportGrain.Week => $"DATEADD(day, -(DATEDIFF(day, '19000101', CAST(({sql}) AS date)) % 7), CAST(({sql}) AS date))",
        ReportGrain.Month => $"DATEFROMPARTS(YEAR(({sql})), MONTH(({sql})), 1)",
        _ => throw new ArgumentOutOfRangeException(nameof(grain), grain.ToString(), null),
    };
}
