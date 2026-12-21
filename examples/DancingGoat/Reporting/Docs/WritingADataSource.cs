#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;

// docs:start new-customers-registration
[assembly: RegisterReportDataSource<NewCustomersSource>(
    "DancingGoat.NewCustomers",
    "New customers",
    Description = "Store customers by the day they were created, with or without a member account.",
    IconName = Icons.UserCheckbox)]
// docs:end new-customers-registration

namespace DancingGoat.Reporting.Docs;

// docs:start new-customers-source
/// <summary>
/// New store customers, counted in code rather than in SQL: reads the customers created in the range through Kentico's object API and
/// groups them as the tile's view asks.
/// </summary>
/// <param name="customers">Reads store customers from the database.</param>
public sealed class NewCustomersSource(IInfoProvider<CustomerInfo> customers) : ReportDataSource
{
    /// <summary>Offers the creation date, whether the customer has a member account, and a count of customers.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(ReportDataSourceBuilder source) => source
        .TimeDimension("Created", "Created")
        .Dimension("HasAccount", "Has an account", ReportDimensionType.Boolean)
        .Measure("Customers", "New customers", ReportFormat.Number);

    /// <summary>Counts the customers created in the query's range, grouped and sorted as the query asks. Reads the database.</summary>
    /// <param name="query">What the tile's view asks for.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Exactly the query's result columns, at most <see cref="ReportQuery.Limit"/> rows.</returns>
    public override async Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken)
    {
        // The range covers whole days: from the first day, up to but not including the day after the last.
        var created = await customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen), nameof(CustomerInfo.CustomerMemberID))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), query.Context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), query.Context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        // One row per combination of the requested groupings (0, 1 or 2), then one value per requested measure.
        var rows = created
            .GroupBy(customer => (First: GroupValue(customer, query.GroupBy.ElementAtOrDefault(0)), Second: GroupValue(customer, query.GroupBy.ElementAtOrDefault(1))))
            .Select(group => (IReadOnlyList<object?>)[
                .. new[] { group.Key.First, group.Key.Second }.Take(query.GroupBy.Count),
                .. query.Measures.Select(measure => (object?)group.Count())])
            .ToList();

        // Sort by the requested column, then keep at most the requested number of rows.
        if (query.Sort is { } sort)
        {
            int column = query.ResultColumns.ToList().IndexOf(sort.Identifier);
            rows = sort.Descending ? [.. rows.OrderByDescending(row => row[column])] : [.. rows.OrderBy(row => row[column])];
        }

        return new ReportRows(query.ResultColumns, [.. rows.Take(query.Limit)]);
    }

    /// <summary>Gives a customer's value for one grouping of the query.</summary>
    /// <param name="customer">The customer.</param>
    /// <param name="grouping">The grouping, or null when the query has fewer groupings.</param>
    /// <returns>The first day of the customer's day, week or month; whether the customer has an account; or null without a grouping.</returns>
    /// <exception cref="InvalidOperationException">When the grouping isn't one this source described.</exception>
    private static object? GroupValue(CustomerInfo customer, ReportGrouping? grouping) => grouping?.Identifier switch
    {
        null => null,
        "Created" => BucketStart(DateOnly.FromDateTime(customer.CustomerCreatedWhen), grouping.Grain ?? ReportGrain.Day),
        "HasAccount" => customer.CustomerMemberID > 0,
        _ => throw new InvalidOperationException($"New customers can't be grouped by {grouping.Identifier}."),
    };

    /// <summary>Gives the first day of the bucket a day falls in.</summary>
    /// <param name="day">The day.</param>
    /// <param name="grain">The buckets the view asked for.</param>
    /// <returns>The day itself, the Monday of its week, or the first day of its month.</returns>
    private static DateOnly BucketStart(DateOnly day, ReportGrain grain) => grain switch
    {
        // DayOfWeek counts from Sunday; report weeks start on Monday.
        ReportGrain.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
        ReportGrain.Month => new DateOnly(day.Year, day.Month, 1),
        ReportGrain.Day or _ => day,
    };
}
// docs:end new-customers-source
