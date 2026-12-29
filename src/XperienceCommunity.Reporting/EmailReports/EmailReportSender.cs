using System.Globalization;
using System.Text.Json;

using CMS.EmailEngine;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Sends every report that is due to the person who subscribed, with what that person may see at that moment.</summary>
/// <param name="subscriptions">The subscriptions, and which reports were sent.</param>
/// <param name="audience">What each user may see.</param>
/// <param name="dashboards">Reads dashboards and tiles.</param>
/// <param name="visibility">Gives the tiles of the view a subscriber starts on.</param>
/// <param name="loader">Loads tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="choices">Reads the options a person may choose.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="emails">Puts emails into the site's queue.</param>
/// <param name="emailOptions">The sender's domain and the domain of links.</param>
/// <param name="options">Whether dashboards are sent by email.</param>
/// <param name="timeProvider">Gives the server's time.</param>
/// <param name="logger">Receives failures, naming subscriptions, dashboards and users by ID only.</param>
internal sealed partial class EmailReportSender(
    ISubscriptionStore subscriptions,
    IDashboardAudience audience,
    ITileStore dashboards,
    TileVisibility visibility,
    TileLoader loader,
    ReportRegistry registry,
    FilterChoices choices,
    TileFilters tileFilters,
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
            return ReportingText.Get("email.notsetup");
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
        string? link = LinkBase();
        if (link is null)
        {
            NoServiceDomain(logger);
        }

        // A tile that timed out for one subscriber isn't waited for again in this run.
        var failedTiles = new HashSet<(int TileId, int ViewId, DateOnly From, DateOnly To, string Filters)>();
        int sent = 0;
        foreach (var (subscription, dueAt) in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                string reason = EmailReportBody.Reason(subscription.AddedBy is { } addedBy ? users.GetValueOrDefault(addedBy)?.Name ?? ReportingText.Get("email.colleague") : null);
                if (users.TryGetValue(subscription.UserId, out var user) && await Send(subscription, dueAt, user, reason, link, failedTiles, cancellationToken))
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

    /// <summary>Sends a user the latest report of a dashboard at once, whether or not they subscribed.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The user.</param>
    /// <param name="schedule">Decides the days the report covers.</param>
    /// <param name="filters">The filter values by filter identifier.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>Null when sent, or why it wasn't.</returns>
    public async Task<string?> SendNow(int dashboardId, int userId, ReportSchedule schedule, IReadOnlyDictionary<string, IReadOnlyList<string>> filters, CancellationToken cancellationToken)
    {
        if ((await audience.ListUsers(cancellationToken)).FirstOrDefault(user => user.Id == userId) is not { } user
            || await FindFor(user, dashboardId, cancellationToken) is not { } dashboard)
        {
            return DashboardAccess.MissingMessage;
        }

        var period = schedule.Period(schedule.LastDue(timeProvider.GetLocalNow().DateTime));
        filters = Of(dashboard, filters);
        return await Deliver(dashboard, user, period, filters, await Prepare(dashboard, user, filters, cancellationToken), EmailReportBody.Reason(null), LinkBase(), [], cancellationToken)
            ? null
            : ReportingText.Get("email.nothing");
    }

    /// <summary>Sends the due report of a subscription, once.</summary>
    /// <param name="subscription">The subscription.</param>
    /// <param name="due">When the report was due.</param>
    /// <param name="user">The subscriber.</param>
    /// <param name="reason">Why they get the email.</param>
    /// <param name="link">The start of the dashboard's address; null for none.</param>
    /// <param name="failedTiles">The tiles that failed to load in this run; gets those that fail now.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>False when the subscriber can't open the dashboard, has no address, the report was already sent, or no tile they may see loaded.</returns>
    private async Task<bool> Send(Subscription subscription, DateTime due, AudienceUser user, string reason, string? link,
        HashSet<(int TileId, int ViewId, DateOnly From, DateOnly To, string Filters)> failedTiles, CancellationToken cancellationToken)
    {
        if (await FindFor(user, subscription.DashboardId, cancellationToken) is not { } dashboard)
        {
            return false;
        }

        // Before the report is recorded as sent, so filters that can't be read now only delay it.
        var filters = Of(dashboard, subscription.Filters);
        var content = await Prepare(dashboard, user, filters, cancellationToken);
        return await subscriptions.TryClaim(subscription.Id, due, cancellationToken)
            && await Deliver(dashboard, user, subscription.Schedule.Period(due), filters, content, reason, link, failedTiles, cancellationToken);
    }

    /// <summary>Leaves out the saved values of filters the dashboard doesn't have. Only selecting a chart item sets those, which an email's reader can't undo.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="filters">The filter values by filter identifier.</param>
    /// <returns>The values that apply.</returns>
    private static Dictionary<string, IReadOnlyList<string>> Of(StoredDashboard dashboard, IReadOnlyDictionary<string, IReadOnlyList<string>> filters) =>
        filters.Where(filter => dashboard.Has(filter.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads a dashboard for a user who can get it by email.</summary>
    /// <param name="user">The user.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard; null when it is gone, the user can't open it, or has no address.</returns>
    private async Task<StoredDashboard?> FindFor(AudienceUser user, int dashboardId, CancellationToken cancellationToken) =>
        !string.IsNullOrWhiteSpace(user.Email)
        && await dashboards.FindDashboard(dashboardId, cancellationToken) is { } dashboard
        && await DashboardAccess.CanOpen(audience, dashboards, user.Id, dashboard, cancellationToken) ? dashboard : null;

    /// <summary>
    /// Finds the view a user starts on with its tiles, and names the filters in use: those chosen for the report, and those the view locks or
    /// opens with, or the dashboard opens with. A choice that is gone, or that the recipient may not
    /// choose, is named as no longer available; the tiles that read it refuse to load.
    /// </summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="user">The recipient, whose access decides a filter's choices.</param>
    /// <param name="filters">The filter values by filter identifier.</param>
    /// <param name="cancellationToken">Cancels reading the filters' options.</param>
    /// <returns>What the email shows.</returns>
    private async Task<ReportContent> Prepare(StoredDashboard dashboard, AudienceUser user, IReadOnlyDictionary<string, IReadOnlyList<string>> filters,
        CancellationToken cancellationToken)
    {
        var viewer = ReportViewer.InAudience(audience, user.Id);
        var context = viewer.FilterContext;
        var (tiles, sheets, viewId) = await visibility.Arrange(dashboard.Id, viewer, cancellationToken);
        var view = sheets.Views.FirstOrDefault(view => view.Id == viewId);
        var ruled = tiles.SelectMany(tile => tileFilters.Reaching(tile, dashboard, view)).Select(filter => filter.Identifier).Where(identifier => FilterRules.Find(identifier, dashboard, view) is not null);
        var applied = new List<AppliedFilter>();
        foreach (string identifier in filters.Keys.Concat(ruled).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var (values, isChosen) = FilterRules.Apply(identifier, filters, dashboard, view);
            if (values is null)
            {
                continue;
            }

            var filter = registry.FindFilter(identifier, dashboard);
            var options = filter is null ? []
                : isChosen ? await choices.List(filter, context, cancellationToken)
                : await choices.Name(filter, values, context, cancellationToken);

            // Of the view's or dashboard's own values only those the reader may see are named, as only those are in the figures.
            var named = isChosen || filter is null ? values.Select(value => options.FirstOrDefault(option => option.Value == value)?.Label ?? FilterChoices.GoneLabel) : options.Select(option => option.Label);
            applied.Add(new AppliedFilter(identifier, filter?.DisplayName ?? identifier, string.Join(", ", named.DefaultIfEmpty(ReportingText.Get("filters.noneavailable")))));
        }

        return new ReportContent(tiles, view, applied);
    }

    /// <summary>Loads the tiles with a user's access, writes the email and puts it into the queue.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="user">The user, who can open it and has an address.</param>
    /// <param name="period">The days it covers.</param>
    /// <param name="filters">The filter values by filter identifier.</param>
    /// <param name="content">The tiles, their view and the filters in use, named.</param>
    /// <param name="reason">Why the user gets the email.</param>
    /// <param name="link">The start of the dashboard's address; null for none.</param>
    /// <param name="failedTiles">The tiles that failed to load in this run, by view, period and filters; gets those that fail now.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>False, without an email, when the user may see no tile or none loaded.</returns>
    private async Task<bool> Deliver(StoredDashboard dashboard, AudienceUser user, (DateOnly From, DateOnly To) period, IReadOnlyDictionary<string, IReadOnlyList<string>> filters,
        ReportContent content, string reason, string? link, HashSet<(int TileId, int ViewId, DateOnly From, DateOnly To, string Filters)> failedTiles, CancellationToken cancellationToken)
    {
        var (from, to) = period;
        string filterKey = JsonSerializer.Serialize(filters);
        var blocks = new List<EmailReportBlock>();
        int failed = 0;
        var viewer = ReportViewer.InAudience(audience, user.Id);
        foreach (var tile in content.Tiles)
        {
            var key = (tile.Placement.TileId, content.View?.Id ?? 0, from, to, filterKey);
            var outcome = failedTiles.Contains(key) ? TileOutcome.Error : await loader.Load(
                dashboard.Id, tile.Placement.TileId, viewer, from, to, filters,
                canUpdate: false, cancellationToken, withSettingsRules: false, viewId: content.View?.Id ?? 0);

            // Hidden from this reader, or removed during the run: the email says nothing about it.
            if (outcome.State == TileState.NotFound)
            {
                continue;
            }

            if (outcome.State == TileState.Error)
            {
                failedTiles.Add(key);
            }

            // An email with nothing but messages helps nobody.
            if (outcome.State is TileState.Error or TileState.NeedsConfiguration)
            {
                failed++;
            }

            var component = registry.FindComponent(tile.ComponentIdentifier);
            var block = EmailReportBlock.For(tile, outcome, component);

            if (outcome.State == TileState.Loaded && component?.IsStatic != true)
            {
                // The email names its filters once, at the top, so a tile that ignores one or has values of its own says so.
                var own = await choices.DescribeFixed(tileFilters.Of(tile, dashboard), tile, content.View, viewer.FilterContext, cancellationToken);
                var ignored = content.Applied.Where(filter => !own.ContainsKey(filter.Identifier)
                    && !tileFilters.Reaching(tile, dashboard, content.View).Any(read => string.Equals(read.Identifier, filter.Identifier, StringComparison.OrdinalIgnoreCase)));

                // The days at the top of the email don't apply to a tile that ignores them.
                bool followsRange = component?.Schema is not { } schema || !ReportViews.TryRead(tile.View, out var view) || schema.ForDate(view!.Date)?.TimeDimension is not null;
                block = block with { Notes = [.. block.Notes, .. followsRange ? Array.Empty<string>() : [ReportingText.Get("email.alldates")], .. outcome.LeavesOutTestTraffic ? [ReportingText.Get("email.testtraffic")] : Array.Empty<string>(), .. own.Values.Select(text => $"{text}."), .. ignored.Select(filter => ReportingText.Get("email.notfiltered", filter.Name))] };
            }

            blocks.Add(block);
        }

        if (failed == blocks.Count)
        {
            NothingLoaded(logger, dashboard.Id, user.Id);
            return false;
        }

        // A line break in a subject would start a new email header.
        string name = dashboard.DisplayName.ReplaceLineEndings(" ");
        string Range(string format)
        {
            string first = from.ToString(format, CultureInfo.CurrentCulture);
            return from == to ? first : $"{first} – {to.ToString(format, CultureInfo.CurrentCulture)}";
        }

        IReadOnlyList<string> intro = [Range("D"), .. content.Applied.Select(filter => $"{filter.Name}: {filter.Value}")];
        string? address = link is null ? null : $"{link}/{dashboard.Id}/dashboard";
        await emails.SendEmail(new EmailMessage
        {
            From = $"no-reply@{emailOptions.Value.SendingDomain}",
            Recipients = user.Email,
            Subject = $"{name}: {Range("d")}",
            EmailFormat = EmailFormatEnum.Both,
            Body = EmailReportBody.Html(name, intro, blocks, address, reason),
            PlainTextBody = EmailReportBody.PlainText(name, intro, blocks, address, reason),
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

    /// <summary>Logs a report that wasn't sent because its reader may see none of its tiles, or none loaded.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The user's ID.</param>
    [LoggerMessage(EventId = 31, EventName = "EMAIL_REPORT_EMPTY", Level = LogLevel.Error,
        Message = "The email report of dashboard {DashboardId} for user {UserId} wasn't sent, because the user may see none of its tiles or none loaded.")]
    private static partial void NothingLoaded(ILogger logger, int dashboardId, int userId);

    /// <summary>Logs that the reports of this run have no link.</summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 32, EventName = "EMAIL_REPORT_NO_LINK", Level = LogLevel.Warning,
        Message = "Email reports are sent without a link to the dashboard, because SystemEmailOptions.ServiceDomain isn't set.")]
    private static partial void NoServiceDomain(ILogger logger);

    /// <summary>A filter of a report, named for its reader.</summary>
    /// <param name="Identifier">The filter's identifier.</param>
    /// <param name="Name">Its display name.</param>
    /// <param name="Value">The label of the chosen value.</param>
    private sealed record AppliedFilter(string Identifier, string Name, string Value);

    /// <summary>What an email shows of a dashboard.</summary>
    /// <param name="Tiles">The tiles in reading order.</param>
    /// <param name="View">The view they are on; null for the whole dashboard.</param>
    /// <param name="Applied">The filters in use.</param>
    private sealed record ReportContent(IReadOnlyList<StoredTile> Tiles, StoredView? View, IReadOnlyList<AppliedFilter> Applied);
}
