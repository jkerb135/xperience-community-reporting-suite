using System.Globalization;

using CMS.EmailEngine;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>
/// The subscriptions to one dashboard. Everyone sees and changes their own; those of others need the permission to manage subscriptions.
/// The caller takes the user and their permission from the session and the dashboard from the page, never from what the client sent, and has
/// checked that the user can open it.
/// </summary>
/// <param name="subscriptions">The stored subscriptions.</param>
/// <param name="sender">Sends one report at once.</param>
/// <param name="audience">Gives the users, their addresses and what they may see.</param>
/// <param name="dashboards">Reads the dashboard and its tiles.</param>
/// <param name="visibility">Tells which tiles the signed-in user may see.</param>
/// <param name="filters">Reads the filters of those tiles.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="emails">Tells whether the site can send email.</param>
/// <param name="options">Whether dashboards are sent by email.</param>
/// <param name="timeProvider">Gives the server's time.</param>
internal sealed class EmailSubscriptions(
    ISubscriptionStore subscriptions,
    EmailReportSender sender,
    IDashboardAudience audience,
    ITileStore dashboards,
    TileVisibility visibility,
    DashboardFilters filters,
    TileFilters tileFilters,
    IEmailService emails,
    IOptions<ReportingOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>Refuses changing the subscription of someone else without the permission for it.</summary>
    internal static string NotAllowedMessage => ReportingText.Get("subscriptions.notallowed");

    /// <summary>Refuses changing a subscription that somebody ended in the meantime.</summary>
    internal static string GoneMessage => ReportingText.Get("subscriptions.gone");

    /// <summary>Tells whether dashboards can be sent by email from this site.</summary>
    /// <param name="options">The reporting options.</param>
    /// <param name="emails">The site's email service.</param>
    /// <returns>True when the option is on and the site is set up to send email.</returns>
    public static bool IsOn(ReportingOptions options, IEmailService emails) => options.EmailReports && emails.ProcessingConfigured;

    /// <summary>Reads what the Subscriptions page shows.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="canManage">Whether the user may manage the subscriptions of others.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The subscriptions the user may see, and what the form offers.</returns>
    public async Task<SubscriptionList> List(int dashboardId, int userId, bool canManage, CancellationToken cancellationToken)
    {
        var users = (await audience.ListUsers(cancellationToken)).ToDictionary(user => user.Id);
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        string Name(int id) => users.TryGetValue(id, out var user) ? user.Name : ReportingText.Get("subscriptions.goneuser", id);
        var problems = new Dictionary<int, string?>();

        // Whoever can't manage the subscriptions of others is shown nobody else, so nobody else's access is read.
        foreach (var user in users.Values.Where(user => canManage || user.Id == userId))
        {
            problems[user.Id] = await FindProblem(user, dashboard, cancellationToken);
        }

        var rows = (await subscriptions.List(cancellationToken))
            .Where(item => item.DashboardId == dashboardId && (canManage || item.UserId == userId))
            .Select(item => new SubscriptionRow(item.UserId, Name(item.UserId), item.UserId == userId,
                item.Schedule.Frequency.ToString(), (int)item.Schedule.Weekday, item.Schedule.Hour, item.Filters,
                item.AddedBy is { } addedBy ? Name(addedBy) : null, problems.GetValueOrDefault(item.UserId, ReportingText.Get("subscriptions.cantsignin"))))
            .OrderByDescending(row => row.IsMe)
            .ThenBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase);
        var people = users.Values
            .Where(user => canManage && user.Id != userId && problems[user.Id] is null)
            .Select(user => new SubscriptionPerson(user.Id, user.Name))
            .OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase);
        return new SubscriptionList(
            IsOn(options.Value, emails),
            canManage,
            userId,
            users.GetValueOrDefault(userId)?.Email,
            timeProvider.GetLocalNow().ToString("t", CultureInfo.CurrentCulture),
            [.. rows],
            [.. people],
            await OfferedFilters(dashboardId, userId, cancellationToken));
    }

    /// <summary>
    /// Subscribes people, or changes one subscription. A new subscription starts with the next report that comes due. Nothing is saved when
    /// anything is wrong, or when one of the people to add already gets the dashboard.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="canManage">Whether the user may manage the subscriptions of others.</param>
    /// <param name="request">What the client sent.</param>
    /// <param name="cancellationToken">Cancels the reads and the writes.</param>
    /// <returns>Null when saved, or why it wasn't.</returns>
    public async Task<string?> Save(int dashboardId, int userId, bool canManage, SubscriptionRequest request, CancellationToken cancellationToken)
    {
        int[] recipients = [.. (request.Recipients ?? []).Distinct()];
        if (recipients.Length == 0)
        {
            return ReportingText.Get("subscriptions.nobody");
        }

        if (!canManage && recipients.Any(id => id != userId))
        {
            return NotAllowedMessage;
        }

        var (schedule, values, problem) = await Check(dashboardId, userId, request, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var users = (await audience.ListUsers(cancellationToken)).ToDictionary(user => user.Id);
        var dashboard = await dashboards.FindDashboard(dashboardId, cancellationToken);
        var changed = new List<Subscription>();
        var subscribed = new List<string>();
        foreach (int id in recipients)
        {
            if (!users.TryGetValue(id, out var user))
            {
                return ReportingText.Get("subscriptions.persongone");
            }

            if (await FindProblem(user, dashboard, cancellationToken) is { } reason)
            {
                return $"{user.Name}: {reason}.";
            }

            var existing = await subscriptions.Find(dashboardId, id, cancellationToken);
            if (existing is null && !request.IsNew)
            {
                return GoneMessage;
            }

            if (existing is not null && request.IsNew)
            {
                subscribed.Add(user.Name);
                continue;
            }

            // Changing only the filters doesn't move the schedule, so a report that is due right now still goes out.
            var lastDue = existing is not null && existing.Schedule == schedule ? existing.LastDue : schedule!.LastDue(timeProvider.GetLocalNow().DateTime);
            changed.Add(new Subscription(0, dashboardId, id, schedule!, values, lastDue, existing is null ? (id == userId ? null : userId) : existing.AddedBy));
        }

        if (subscribed.Count > 0)
        {
            return ReportingText.Get("subscriptions.alreadysubscribed", string.Join(", ", subscribed));
        }

        foreach (var subscription in changed)
        {
            await subscriptions.Save(subscription, cancellationToken);
        }

        return null;
    }

    /// <summary>Ends a subscription; does nothing when there is none.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="canManage">Whether the user may manage the subscriptions of others.</param>
    /// <param name="recipientId">The user who gets the emails, from the client.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>Null when it is gone, or why it isn't.</returns>
    public async Task<string?> Stop(int dashboardId, int userId, bool canManage, int recipientId, CancellationToken cancellationToken)
    {
        if (!canManage && recipientId != userId)
        {
            return NotAllowedMessage;
        }

        await subscriptions.Remove(dashboardId, recipientId, cancellationToken);
        return null;
    }

    /// <summary>Sends the signed-in user one report with the given choices and their own access, without saving them.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="request">What the client sent; its recipients are ignored.</param>
    /// <param name="cancellationToken">Stops before the next tile.</param>
    /// <returns>Null when sent, or why it wasn't.</returns>
    public async Task<string?> SendNow(int dashboardId, int userId, SubscriptionRequest request, CancellationToken cancellationToken)
    {
        var (schedule, values, problem) = await Check(dashboardId, userId, request, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        return string.IsNullOrWhiteSpace((await audience.ListUsers(cancellationToken)).FirstOrDefault(user => user.Id == userId)?.Email)
            ? ReportingText.Get("subscriptions.ownaddressmissing")
            : await sender.SendNow(dashboardId, userId, schedule!, values, cancellationToken);
    }

    /// <summary>Tells why a user would get no email of a dashboard.</summary>
    /// <param name="user">The user.</param>
    /// <param name="dashboard">The dashboard; null when it is gone.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The reason; null when they would get it.</returns>
    private async Task<string?> FindProblem(AudienceUser user, StoredDashboard? dashboard, CancellationToken cancellationToken)
    {
        if (dashboard is null || !await DashboardAccess.CanOpen(audience, dashboards, user.Id, dashboard, cancellationToken))
        {
            return ReportingText.Get("subscriptions.cantopen");
        }

        return string.IsNullOrWhiteSpace(user.Email) ? ReportingText.Get("subscriptions.noaddress") : null;
    }

    /// <summary>Reads the filters of the tiles the signed-in user sees.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="withUnoffered">Whether to include those the user can't choose, because the dashboard doesn't have them or every tile ignores them.</param>
    /// <returns>The filters with their choices.</returns>
    private async Task<IReadOnlyList<DashboardFilter>> OfferedFilters(int dashboardId, int userId, CancellationToken cancellationToken, bool withUnoffered = false)
    {
        var viewer = ReportViewer.InAudience(audience, userId);
        var shown = (await visibility.Arrange(dashboardId, viewer, cancellationToken)).Tiles;
        var tiles = await visibility.List(shown, viewer, cancellationToken);
        var read = await filters.List(await dashboards.FindDashboard(dashboardId, cancellationToken), tiles.Where(item => item.IsVisible).Select(item => item.Tile), viewer, cancellationToken, ruled: withUnoffered ? [] : null);

        // An email has no chart items to select.
        return [.. read.Where(filter => !filter.ByItemOnly)];
    }

    /// <summary>Tells whether a tile reads a filter that the dashboard doesn't have, for example because an editor removed it after somebody subscribed.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="identifier">The filter's identifier, from the client.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>True when one does and the dashboard doesn't have it.</returns>
    private async Task<bool> IsTakenOff(int dashboardId, string identifier, CancellationToken cancellationToken) =>
        await dashboards.FindDashboard(dashboardId, cancellationToken) is { } dashboard && !dashboard.Has(identifier)
        && (await dashboards.List(dashboardId, cancellationToken)).SelectMany(tile => tileFilters.Of(tile, dashboard))
            .Any(filter => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase));

    /// <summary>Checks the schedule and filters the client sent.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="userId">The signed-in user, whose filters may be chosen.</param>
    /// <param name="request">What the client sent.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The schedule and the chosen filters, or what is wrong; without a problem the schedule isn't null.</returns>
    private async Task<(ReportSchedule? Schedule, IReadOnlyDictionary<string, IReadOnlyList<string>> Filters, string? Problem)> Check(
        int dashboardId, int userId, SubscriptionRequest request, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, IReadOnlyList<string>>();
        if (!IsOn(options.Value, emails))
        {
            return (null, values, ReportingText.Get("subscriptions.off"));
        }

        // TryParse also takes numbers, defined or not.
        if (!Enum.TryParse<ReportFrequency>(request.Frequency, out var frequency) || !Enum.IsDefined(frequency)
            || !Enum.IsDefined((DayOfWeek)request.Weekday) || request.Hour is < 0 or > 23)
        {
            return (null, values, ReportingText.Get("subscriptions.schedulemissing"));
        }

        var offered = await OfferedFilters(dashboardId, userId, cancellationToken);
        foreach (var (identifier, chosen) in (request.Filters ?? []).Where(filter => filter.Value is { Count: > 0 }))
        {
            bool IsIt(DashboardFilter filter) => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase);
            if (offered.FirstOrDefault(IsIt) is not { } filter)
            {
                // Values of a filter the dashboard doesn't have or every tile ignores can't be changed in the panel: kept as they were, unused until the
                // filter is offered again, when the tile loader checks them against the person's choices.
                if ((await OfferedFilters(dashboardId, userId, cancellationToken, withUnoffered: true)).Any(IsIt) || await IsTakenOff(dashboardId, identifier, cancellationToken))
                {
                    values[identifier] = chosen;
                    continue;
                }

                return (null, values, ReportingText.Get("subscriptions.filtergone"));
            }

            if (!chosen.All(value => filter.Options.Any(option => option.Value == value)))
            {
                return (null, values, FilterChoices.GoneMessage(filter.DisplayName));
            }

            values[filter.Identifier] = [.. chosen.Distinct(StringComparer.Ordinal)];
        }

        return (new ReportSchedule(frequency, (DayOfWeek)request.Weekday, request.Hour), values, null);
    }
}
