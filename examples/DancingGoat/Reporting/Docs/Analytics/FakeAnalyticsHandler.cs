#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.WebUtilities;

namespace DancingGoat.Reporting.Docs.Analytics;

/// <summary>
/// Stands in for the network: answers the analytics client's calls with made-up visits, the same ones every time. Uses no network and no account.
/// </summary>
public sealed class FakeAnalyticsHandler : HttpMessageHandler
{
    /// <summary>The rows on one page of sessions.</summary>
    private const int PageSize = 100;

    /// <summary>The people who visit now and then.</summary>
    private const int People = 400;

    private static readonly string[] channels = ["Organic search", "Direct", "Social", "Email", "Referral"];

    /// <summary>Answers a call for sessions or visitors.</summary>
    /// <param name="request">The call.</param>
    /// <param name="cancellationToken">Cancels the answer.</param>
    /// <returns>The answer as JSON; 404 for any other address.</returns>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var address = request.RequestUri!;
        var parameters = QueryHelpers.ParseQuery(address.Query).ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
        object? answer = address.AbsolutePath switch
        {
            "/sessions" => Sessions(parameters),
            "/visitors" => Visitors(parameters),
            _ => null,
        };
        return Task.FromResult(answer is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(answer) });
    }

    /// <summary>Counts the sessions and page views of each day and channel.</summary>
    /// <param name="parameters">The range and the page number.</param>
    /// <returns>One page of rows, with the number of the next page or null.</returns>
    private static object Sessions(Dictionary<string, string> parameters)
    {
        int page = int.Parse(parameters["page"], CultureInfo.InvariantCulture);
        var rows = Visits(parameters)
            .GroupBy(visit => (visit.Date, visit.Channel))
            .Select(group => new DailySessions(group.Key.Date, group.Key.Channel, group.Count(), group.Sum(visit => visit.PageViews)))
            .ToList();
        return new { rows = rows.Skip((page - 1) * PageSize).Take(PageSize), nextPage = page * PageSize < rows.Count ? page + 1 : (int?)null };
    }

    /// <summary>Counts the different people in each group.</summary>
    /// <param name="parameters">The range, groupings, order and limit.</param>
    /// <returns>The groups; one with the total when nothing is grouped by.</returns>
    private static object Visitors(Dictionary<string, string> parameters)
    {
        string[] groupBy = parameters["groupBy"].Split(',', StringSplitOptions.RemoveEmptyEntries);
        DateOnly? Bucket(DateOnly day) => groupBy.Contains("month") ? day.AddDays(1 - day.Day)
            : groupBy.Contains("week") ? day.AddDays(-(((int)day.DayOfWeek + 6) % 7))
            : groupBy.Contains("day") ? day
            : null;
        var visits = Visits(parameters).ToList();
        var groups = groupBy.Length == 0
            ? [new VisitorGroup(visits.Select(visit => visit.Person).Distinct().Count(), null, null)]
            : visits.GroupBy(visit => (Date: Bucket(visit.Date), Channel: groupBy.Contains("channel") ? visit.Channel : null))
                .Select(group => new VisitorGroup(group.Select(visit => visit.Person).Distinct().Count(), group.Key.Date, group.Key.Channel));
        string sort = parameters["sort"];
        Func<VisitorGroup, IComparable?> key = sort.TrimStart('-') switch
        {
            "date" => group => group.Date,
            "channel" => group => group.Channel,
            _ => group => group.Visitors,
        };
        return (sort.StartsWith('-') ? groups.OrderByDescending(key) : groups.OrderBy(key)).Take(int.Parse(parameters["limit"], CultureInfo.InvariantCulture));
    }

    /// <summary>Makes up the visits of a range. A day has the same visits in every range, and fewer at weekends.</summary>
    /// <param name="parameters">The range.</param>
    /// <returns>The visits in day order; a person has at most one a day.</returns>
    private static IEnumerable<(DateOnly Date, int Person, string Channel, int PageViews)> Visits(Dictionary<string, string> parameters)
    {
        var to = DateOnly.ParseExact(parameters["to"], "yyyy-MM-dd", CultureInfo.InvariantCulture);
        for (var day = DateOnly.ParseExact(parameters["from"], "yyyy-MM-dd", CultureInfo.InvariantCulture); day <= to; day = day.AddDays(1))
        {
            var random = new Random(day.DayNumber);
            double chance = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.04 : 0.08;
            for (int person = 0; person < People; person++)
            {
                if (random.NextDouble() < chance)
                {
                    // Most people come through their usual channel, some through another one, so channels share visitors.
                    string channel = channels[random.NextDouble() < 0.8 ? person % channels.Length : random.Next(channels.Length)];
                    yield return (day, person, channel, random.Next(1, 9));
                }
            }
        }
    }
}
