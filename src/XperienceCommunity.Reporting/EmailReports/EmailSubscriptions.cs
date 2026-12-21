using System.Globalization;

using CMS.EmailEngine;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>
/// The signed-in user's own subscription to a dashboard. The caller takes the user from the session and the dashboard from the page, never
/// from what the client sent, and has checked that the user can open it.
/// </summary>
/// <param name="subscriptions">The stored subscriptions.</param>
/// <param name="sender">Sends one report at once.</param>
/// <param name="audience">Gives the user's email address.</param>
/// <param name="tiles">Reads the dashboard's tiles, for the filters they use.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="services">Creates the filters, to check the chosen values.</param>
/// <param name="emails">Tells whether the site can send email.</param>
/// <param name="options">Whether dashboards are sent by email.</param>
/// <param name="timeProvider">Gives the server's time.</param>
internal sealed class EmailSubscriptions(
    ISubscriptionStore subscriptions,
    EmailReportSender sender,
    IDashboardAudience audience,
    ITileStore tiles,
    ReportRegistry registry,
    IServiceProvider services,
    IEmailService emails,
    IOptions<ReportingOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>Tells whether dashboards can be sent by email from this site.</summary>
    /// <param name="options">The reporting options.</param>
    /// <param name="emails">The site's email service.</param>
    /// <returns>True when the option is on and the site is set up to send email.</returns>
    public static bool IsOn(ReportingOptions options, IEmailService emails) => options.EmailReports && emails.ProcessingConfigured;

    /// <summary>Reads what the panel shows.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The user's address and subscription, and the server's time.</returns>
    public async Task<SubscriptionResult> Get(int dashboardId, int userId, CancellationToken cancellationToken) => new(
        await FindAddress(userId, cancellationToken),
        timeProvider.GetLocalNow().ToString("t", CultureInfo.CurrentCulture),
        await subscriptions.Find(dashboardId, userId, cancellationToken) is { } found
            ? new SubscriptionChoice
            {
                Frequency = found.Schedule.Frequency.ToString(),
                Weekday = (int)found.Schedule.Weekday,
                Hour = found.Schedule.Hour,
                Filters = found.Filters.ToDictionary(),
            }
            : null);

    /// <summary>Subscribes the user, or changes their subscription. The first report is the next one that comes due.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="choice">What the client sent.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>Null when saved, or why it wasn't.</returns>
    public async Task<string?> Save(int dashboardId, int userId, SubscriptionChoice choice, CancellationToken cancellationToken)
    {
        var (schedule, filters, problem) = await Check(dashboardId, userId, choice, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        // Changing only the filters doesn't move the schedule, so a report that is due right now still goes out.
        var existing = await subscriptions.Find(dashboardId, userId, cancellationToken);
        var lastDue = existing is not null && existing.Schedule == schedule ? existing.LastDue : schedule!.LastDue(timeProvider.GetLocalNow().DateTime);
        await subscriptions.Save(new Subscription(0, dashboardId, userId, schedule!, filters, lastDue), cancellationToken);
        return null;
    }

    /// <summary>Ends the user's subscription.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when it is gone.</returns>
    public Task Stop(int dashboardId, int userId, CancellationToken cancellationToken) => subscriptions.Remove(dashboardId, userId, cancellationToken);

    /// <summary>Sends the user one report with the given choices, without saving them.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="choice">What the client sent.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>Null when sent, or why it wasn't.</returns>
    public async Task<string?> SendNow(int dashboardId, int userId, SubscriptionChoice choice, CancellationToken cancellationToken)
    {
        var (schedule, filters, problem) = await Check(dashboardId, userId, choice, cancellationToken);
        return problem ?? await sender.SendNow(dashboardId, userId, schedule!, filters, cancellationToken);
    }

    /// <summary>Checks what the client sent.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="choice">What the client sent.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The schedule and the chosen filters, or what is wrong; without a problem the schedule isn't null.</returns>
    private async Task<(ReportSchedule? Schedule, IReadOnlyDictionary<string, string?> Filters, string? Problem)> Check(
        int dashboardId, int userId, SubscriptionChoice choice, CancellationToken cancellationToken)
    {
        var filters = new Dictionary<string, string?>();
        if (!IsOn(options.Value, emails))
        {
            return (null, filters, "This site doesn't send dashboards by email.");
        }

        if (string.IsNullOrWhiteSpace(await FindAddress(userId, cancellationToken)))
        {
            return (null, filters, "Your user has no email address. Ask an administrator to add one.");
        }

        // TryParse also takes numbers, defined or not.
        if (!Enum.TryParse<ReportFrequency>(choice.Frequency, out var frequency) || !Enum.IsDefined(frequency)
            || !Enum.IsDefined((DayOfWeek)choice.Weekday) || choice.Hour is < 0 or > 23)
        {
            return (null, filters, "Choose how often, on which day and at what hour to get the email.");
        }

        var read = (await tiles.List(dashboardId, cancellationToken))
            .SelectMany(tile => registry.FindComponent(tile.ComponentIdentifier)?.Filters ?? [])
            .DistinctBy(filter => filter.Identifier)
            .ToList();
        foreach (var (identifier, value) in (choice.Filters ?? []).Where(filter => !string.IsNullOrEmpty(filter.Value)))
        {
            if (read.Find(filter => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase)) is not { } filter)
            {
                return (null, filters, "This dashboard no longer has one of the chosen filters. Reload the page and try again.");
            }

            var choices = await ((ReportFilter)services.GetRequiredService(filter.FilterType)).GetOptions(cancellationToken);
            if (!choices.Any(option => option.Value == value))
            {
                return (null, filters, $"The chosen value of the filter “{filter.DisplayName}” no longer exists. Choose another.");
            }

            filters[filter.Identifier] = value;
        }

        return (new ReportSchedule(frequency, (DayOfWeek)choice.Weekday, choice.Hour), filters, null);
    }

    /// <summary>Gives a user's email address.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The address; null or empty for none.</returns>
    private async Task<string?> FindAddress(int userId, CancellationToken cancellationToken) =>
        (await audience.ListUsers(cancellationToken)).FirstOrDefault(user => user.Id == userId)?.Email;
}
