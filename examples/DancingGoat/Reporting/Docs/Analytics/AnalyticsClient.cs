#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;

namespace DancingGoat.Reporting.Docs.Analytics;

// docs:start analytics-client
/// <summary>Reads a web analytics service. Any failure throws, so a tile shows an error and never a number that is too low.</summary>
/// <param name="http">The client, with the service's address.</param>
public sealed class AnalyticsClient(HttpClient http)
{
    /// <summary>Reads answers strictly: a missing field is an error instead of a 0.</summary>
    private static readonly JsonSerializerOptions strict = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    /// <summary>Reads the sessions of each day and channel, page by page. Calls the service once per page.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="maxRows">Stops after the page that passes this many rows, so the caller can tell that there are too many.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <returns>All the rows, or more than <paramref name="maxRows"/> of them.</returns>
    /// <exception cref="HttpRequestException">When the service fails, on any page.</exception>
    public async Task<IReadOnlyList<DailySessions>> GetSessions(DateOnly from, DateOnly to, int maxRows, CancellationToken cancellationToken)
    {
        var rows = new List<DailySessions>();
        for (int? page = 1; page is not null && rows.Count <= maxRows;)
        {
            var answer = await Get<SessionsPage>($"sessions?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}", cancellationToken);
            rows.AddRange(answer.Rows);
            page = answer.NextPage;
        }

        return rows;
    }

    /// <summary>Asks the service to count unique visitors per group. Calls the service once.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="groupBy">What to group by: <c>channel</c>, and one of <c>day</c>, <c>week</c> and <c>month</c>; empty for one total.</param>
    /// <param name="sort">The field to sort by, with a minus in front for largest first; null for any order.</param>
    /// <param name="limit">The most groups.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The groups; a field not grouped by is null.</returns>
    /// <exception cref="HttpRequestException">When the service fails.</exception>
    public Task<IReadOnlyList<VisitorGroup>> GetVisitors(DateOnly from, DateOnly to, IEnumerable<string> groupBy, string? sort, int limit, CancellationToken cancellationToken) =>
        Get<IReadOnlyList<VisitorGroup>>($"visitors?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&groupBy={string.Join(",", groupBy)}&sort={sort}&limit={limit}", cancellationToken);

    /// <summary>Calls the service and reads its answer.</summary>
    /// <typeparam name="T">The class of the answer.</typeparam>
    /// <param name="address">The address, written the same in every culture.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="HttpRequestException">When the service answers with an error status.</exception>
    /// <exception cref="JsonException">When the answer is empty or lacks a field.</exception>
    private async Task<T> Get<T>(FormattableString address, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<T>(address.ToString(CultureInfo.InvariantCulture), strict, cancellationToken)
            ?? throw new JsonException("The analytics service answered with nothing.");

    /// <summary>One page of sessions.</summary>
    /// <param name="Rows">The rows.</param>
    /// <param name="NextPage">The number of the next page; null on the last one.</param>
    private sealed record SessionsPage(IReadOnlyList<DailySessions> Rows, int? NextPage);
}

/// <summary>The sessions of one day and channel.</summary>
/// <param name="Date">The day.</param>
/// <param name="Channel">The channel, such as "Email".</param>
/// <param name="Sessions">The number of sessions.</param>
/// <param name="PageViews">The pages viewed in them.</param>
public sealed record DailySessions(DateOnly Date, string Channel, int Sessions, int PageViews);

/// <summary>The unique visitors of one group.</summary>
/// <param name="Visitors">The number of different people.</param>
/// <param name="Date">The first day of the group's day, week or month; null when not grouped by time.</param>
/// <param name="Channel">The group's channel; null when not grouped by it.</param>
public sealed record VisitorGroup(int Visitors, DateOnly? Date, string? Channel);
// docs:end analytics-client

/// <summary>Registers the analytics client.</summary>
public static class AnalyticsServices
{
    // docs:start analytics-services
    /// <summary>Adds the analytics client. The example site has no analytics account, so a fake answers instead of the network.</summary>
    /// <param name="services">The site's services.</param>
    public static void AddWebsiteAnalytics(this IServiceCollection services) =>
        services.AddHttpClient<AnalyticsClient>(client => client.BaseAddress = new Uri("https://analytics.example/"))
            .ConfigurePrimaryHttpMessageHandler(() => new FakeAnalyticsHandler());
    // docs:end analytics-services
}
