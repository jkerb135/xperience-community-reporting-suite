using System.Globalization;

using CMS.EmailEngine;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Sends every report that is due to the person who subscribed, with what that person may see at that moment.</summary>
/// <param name="subscriptions">The subscriptions, and which reports were sent.</param>
/// <param name="audience">What each user may see.</param>
/// <param name="dashboards">Reads dashboards and tiles.</param>
/// <param name="loader">Loads tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="emails">Puts emails into the site's queue.</param>
/// <param name="emailOptions">The sender's domain and the domain of links.</param>
/// <param name="options">Whether dashboards are sent by email.</param>
/// <param name="timeProvider">Gives the server's time.</param>
/// <param name="logger">Receives failures, naming subscriptions by ID only.</param>
internal sealed partial class EmailReportSender(
    ISubscriptionStore subscriptions,
    IDashboardAudience audience,
    ITileStore dashboards,
    TileLoader loader,
    ReportRegistry registry,
    IEmailService emails,
    IOptions<SystemEmailOptions> emailOptions,
    IOptions<ReportingOptions> options,
    TimeProvider timeProvider,
    ILogger<EmailReportSender> logger)
{
    /// <summary>
    /// Sends the reports that are due. A report is recorded as sent before its tiles load, so a crash can lose it but never send it twice.
    /// A subscriber who can't open the dashboard gets nothing, and the report stays due. One that fails is logged and doesn't stop the others.
    /// </summary>
    /// <param name="cancellationToken">Stops before the next report or tile.</param>
    /// <returns>What was done, without names.</returns>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is canceled.</exception>
    public async Task<string> SendDue(CancellationToken cancellationToken)
    {
        if (!options.Value.EmailReports)
        {
            return "Dashboards aren't sent by email: ReportingOptions.EmailReports is off.";
        }

        if (!emails.ProcessingConfigured)
        {
            return "This site isn't set up to send email.";
        }

        var now = timeProvider.GetLocalNow().DateTime;
        var due = (await subscriptions.List(cancellationToken))
            .Select(subscription => (Subscription: subscription, Due: subscription.Schedule.LastDue(now)))
            .Where(item => item.Due > item.Subscription.LastDue)
            .ToList();
        if (due.Count == 0)
        {
            return string.Empty;
        }

        // Read once per run. When it fails, nothing is sent and every report stays due.
        var users = (await audience.ListUsers(cancellationToken)).ToDictionary(user => user.Id);
        var link = LinkBase();
        if (link is null)
        {
            NoServiceDomain(logger);
        }

        // A tile that timed out for one subscriber isn't waited for again in this run.
        var failedTiles = new HashSet<(int TileId, DateOnly From, DateOnly To)>();
        var sent = 0;
        foreach (var (subscription, dueAt) in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (users.TryGetValue(subscription.UserId, out var user) && await Send(subscription, dueAt, user, link, failedTiles, cancellationToken))
                {
                    sent++;
                }
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                SendFailed(logger, exception, subscription.Id);
            }
        }

        return $"{sent} of {due.Count} due reports sent.";
    }

    /// <summary>Loads one report with its subscriber's access and puts it into the email queue.</summary>
    /// <param name="subscription">The subscription.</param>
    /// <param name="due">When the report was due.</param>
    /// <param name="user">The subscriber.</param>
    /// <param name="link">The start of the dashboard's address; null for none.</param>
    /// <param name="failedTiles">The tiles that failed to load in this run, by period; gets those that fail now.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>False when the subscriber can't open the dashboard, has no address, the report was already sent, or no tile loaded.</returns>
    private async Task<bool> Send(Subscription subscription, DateTime due, AudienceUser user, string? link,
        HashSet<(int TileId, DateOnly From, DateOnly To)> failedTiles, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email)
            || await dashboards.FindDashboard(subscription.DashboardId, cancellationToken) is not { } dashboard
            || !DashboardAccess.CanOpen(audience, user.Id, dashboard.WorkspaceId)
            || !await subscriptions.TryClaim(subscription.Id, due, cancellationToken))
        {
            return false;
        }

        var (from, to) = subscription.Schedule.Period(due);
        var blocks = new List<EmailReportBlock>();
        var failed = 0;
        foreach (var tile in await dashboards.List(dashboard.Id, cancellationToken))
        {
            var key = (tile.Placement.TileId, from, to);
            var outcome = failedTiles.Contains(key) ? TileOutcome.Error : await loader.Load(
                dashboard.Id, tile.Placement.TileId, from, to, new Dictionary<string, string?>(),
                permission => Task.FromResult(audience.HasPermission(user.Id, permission)),
                workspace => Task.FromResult(audience.CanView(user.Id, workspace)),
                canUpdate: false, cancellationToken, withSettingsRules: false);
            if (outcome.State == TileState.Error)
            {
                failedTiles.Add(key);
                failed++;
            }

            blocks.Add(EmailReportBlock.For(tile, outcome, registry.FindComponent(tile.ComponentIdentifier)));
        }

        if (failed == blocks.Count)
        {
            NothingLoaded(logger, subscription.Id, dashboard.Id);
            return false;
        }

        // A line break in a subject would start a new email header.
        var name = dashboard.DisplayName.ReplaceLineEndings(" ");
        var period = from == to
            ? from.ToString("D", CultureInfo.CurrentCulture)
            : $"{from.ToString("D", CultureInfo.CurrentCulture)} – {to.ToString("D", CultureInfo.CurrentCulture)}";
        var address = link is null ? null : $"{link}/{dashboard.Id}/dashboard";
        await emails.SendEmail(new EmailMessage
        {
            From = $"no-reply@{emailOptions.Value.SendingDomain}",
            Recipients = user.Email,
            Subject = $"{name}: {from.ToString("d", CultureInfo.CurrentCulture)}{(from == to ? string.Empty : $" – {to.ToString("d", CultureInfo.CurrentCulture)}")}",
            EmailFormat = EmailFormatEnum.Both,
            Body = EmailReportBody.Html(name, period, blocks, address),
            PlainTextBody = EmailReportBody.PlainText(name, period, blocks, address),
        });
        return true;
    }

    /// <summary>Gives the address of the dashboard list that shows every dashboard, which every subscriber can open.</summary>
    /// <returns>The address without a slash at the end; null when the site has no service domain.</returns>
    private string? LinkBase() => emailOptions.Value.ServiceDomain is { } domain && !string.IsNullOrWhiteSpace(domain)
        ? $"https://{domain.Trim('/')}/admin/dashboards/{DashboardsWorkspacePage.AllSlug}/list"
        : null;

    /// <summary>Logs a report that failed; it isn't sent again when it was already recorded as sent.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="subscriptionId">The subscription's ID.</param>
    [LoggerMessage(EventId = 30, EventName = "EMAIL_REPORT_FAILED", Level = LogLevel.Error, Message = "The email report of subscription {SubscriptionId} failed.")]
    private static partial void SendFailed(ILogger logger, Exception exception, int subscriptionId);

    /// <summary>Logs a report that wasn't sent because none of its tiles loaded.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="subscriptionId">The subscription's ID.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    [LoggerMessage(EventId = 31, EventName = "EMAIL_REPORT_EMPTY", Level = LogLevel.Error,
        Message = "The email report of subscription {SubscriptionId} wasn't sent, because no tile of dashboard {DashboardId} loaded.")]
    private static partial void NothingLoaded(ILogger logger, int subscriptionId, int dashboardId);

    /// <summary>Logs that the reports of this run have no link.</summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 32, EventName = "EMAIL_REPORT_NO_LINK", Level = LogLevel.Warning,
        Message = "Email reports are sent without a link to the dashboard, because SystemEmailOptions.ServiceDomain isn't set.")]
    private static partial void NoServiceDomain(ILogger logger);
}
