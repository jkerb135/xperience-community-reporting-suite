
using CMS.Core;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.EmailEngine;
using CMS.Membership;
using CMS.Membership.Internal;

using Kentico.Membership;
using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Export;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Traffic;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Stored dashboards and tiles held in memory instead of the database.</summary>
internal sealed class FakeTiles : ITileStore
{
    private readonly Dictionary<int, StoredTile> tiles = [];

    /// <summary>Gets the stored dashboards; one the test adds needs an ID of its own. A test that only adds tiles gets a dashboard for everyone.</summary>
    public List<StoredDashboard> Dashboards { get; } = [];

    /// <summary>Gets the site's workspaces.</summary>
    public List<StoredWorkspace> Workspaces { get; } = [new(5, "Tests.Team", "Team"), new(6, "Tests.Other", "Other team")];

    /// <summary>Gets the saved views by dashboard, in their order.</summary>
    public Dictionary<int, IReadOnlyList<StoredView>> Views { get; } = [];

    /// <summary>Gets the roles of the users.</summary>
    public Dictionary<int, int[]> Roles { get; } = [];

    /// <summary>Gets the IDs of the administrators.</summary>
    public HashSet<int> Administrators { get; } = [];

    /// <summary>Gets or sets whether reading views fails.</summary>
    public bool ViewsBroken { get; set; }

    /// <summary>Gets how many tiles are stored on all dashboards.</summary>
    public int Count => tiles.Count;

    /// <inheritdoc />
    public Task<StoredDashboard?> FindDashboard(string codeName, CancellationToken cancellationToken) =>
        Task.FromResult(Dashboards.Find(dashboard => string.Equals(dashboard.CodeName, codeName, StringComparison.OrdinalIgnoreCase)));

    /// <inheritdoc />
    public Task<StoredDashboard?> FindDashboard(int dashboardId, CancellationToken cancellationToken) =>
        Task.FromResult(Dashboards.Find(dashboard => dashboard.Id == dashboardId)
            ?? (tiles.Values.Any(tile => tile.DashboardId == dashboardId) ? new StoredDashboard(dashboardId, $"Tests.Dashboard{dashboardId}", "Dashboard", 30) : null));

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<StoredWorkspace>>(Workspaces);

    /// <inheritdoc />
    public Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> ListDashboards(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>>(
            [.. Dashboards.Select(dashboard => (dashboard, tiles.Values.Count(tile => tile.DashboardId == dashboard.Id)))]);

    /// <summary>Gets the dashboards saved before a dashboard had one list of filters: the filters each hid and those added to it.</summary>
    public Dictionary<int, (string[] Hidden, string[] Added)> WithoutFilterList { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<(int DashboardId, IReadOnlyList<string> Hidden, IReadOnlyList<string> Added)>> ListWithoutFilterList(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<(int DashboardId, IReadOnlyList<string> Hidden, IReadOnlyList<string> Added)>>(
            [.. WithoutFilterList.Select(old => (old.Key, (IReadOnlyList<string>)old.Value.Hidden, (IReadOnlyList<string>)old.Value.Added))]);

    /// <inheritdoc />
    public Task WriteFilterList(int dashboardId, IReadOnlyList<string> filters, CancellationToken cancellationToken)
    {
        int index = Dashboards.FindIndex(stored => stored.Id == dashboardId);
        Dashboards[index] = Dashboards[index] with { Filters = filters, FiltersByAnyItem = false };
        WithoutFilterList.Remove(dashboardId);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ReplaceDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken)
    {
        int index = Dashboards.FindIndex(stored => stored.Id == dashboard.Id);
        Dashboards[index] = dashboard with { CodeName = Dashboards[index].CodeName, Audience = Dashboards[index].Audience };
        foreach (var (tileId, _) in tiles.Where(tile => tile.Value.DashboardId == dashboard.Id).ToList())
        {
            tiles.Remove(tileId);
        }

        foreach (var tile in newTiles)
        {
            Add(tile with { DashboardId = dashboard.Id });
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<int> AddDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken)
    {
        int dashboardId = Dashboards.Select(stored => stored.Id).Append(0).Max() + 1;
        Dashboards.Add(dashboard with { Id = dashboardId, CodeName = dashboard.CodeName.Length == 0 ? $"Tests.Copy{dashboardId}" : dashboard.CodeName });
        var ids = new Dictionary<int, int>();
        foreach (var tile in newTiles)
        {
            ids[tile.Placement.TileId] = Add(tile with { DashboardId = dashboardId });
        }

        int next = Views.Values.SelectMany(views => views).Select(view => view.Id).Append(0).Max() + 1;
        Views[dashboardId] = [.. newViews.Select(view => view with { Id = next++, Places = [.. view.Places.Select(place => place with { TileId = ids[place.TileId] })] })];
        return Task.FromResult(dashboardId);
    }

    /// <summary>Stores a tile of <see cref="ProbeWidget"/> unless another widget is given.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="dashboardId">The dashboard it belongs to.</param>
    /// <param name="properties">The settings JSON.</param>
    /// <param name="widget">The widget identifier.</param>
    public void Add(int tileId, int dashboardId = 1, string? properties = null, string widget = "Tests.Probe") =>
        tiles[tileId] = new StoredTile(dashboardId, ReportComponentKind.Widget, widget, null, properties) { Placement = new(tileId, 0, tileId * 4, 4, 3) };

    /// <summary>Stores a data source tile, of <see cref="ProbeSource"/> unless another source is given.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="view">The view JSON.</param>
    /// <param name="source">The data source identifier.</param>
    /// <param name="properties">The settings JSON; null for the defaults.</param>
    public void AddSource(int tileId, string? view, string source = "Tests.Source", string? properties = null) =>
        tiles[tileId] = new StoredTile(1, ReportComponentKind.DataSource, source, view, properties) { Placement = new(tileId, 0, tileId * 4, 4, 3) };

    /// <inheritdoc />
    public Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken) => Task.FromResult(tiles.GetValueOrDefault(tileId));

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredTile>> List(int dashboardId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredTile>>([.. tiles.Values.Where(tile => tile.DashboardId == dashboardId)
            .OrderBy(tile => tile.Placement.Y).ThenBy(tile => tile.Placement.X).ThenBy(tile => tile.Placement.TileId)]);

    /// <inheritdoc />
    public Task ReplaceTiles(int dashboardId, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken, FilterList? filters = null)
    {
        if (filters is not null)
        {
            int index = Dashboards.FindIndex(dashboard => dashboard.Id == dashboardId);
            Dashboards[index] = Dashboards[index].With(filters);
        }

        var kept = newTiles.Where(tile => tiles.GetValueOrDefault(tile.Placement.TileId)?.DashboardId == dashboardId).ToList();
        foreach (var (tileId, _) in tiles.Where(tile => tile.Value.DashboardId == dashboardId).ToList())
        {
            tiles.Remove(tileId);
        }

        foreach (var tile in kept)
        {
            tiles[tile.Placement.TileId] = tile;
        }

        var ids = kept.ToDictionary(tile => tile.Placement.TileId, tile => tile.Placement.TileId);
        foreach (var tile in newTiles.Except(kept))
        {
            ids[tile.Placement.TileId] = Add(tile with { DashboardId = dashboardId });
        }

        int next = Views.Values.SelectMany(views => views).Select(view => view.Id).Append(0).Max() + 1;
        var before = (Views.GetValueOrDefault(dashboardId) ?? []).ToDictionary(view => view.Id);
        Views[dashboardId] = [.. newViews.Select(view => WithAudience(view, before.GetValueOrDefault(view.Id)?.Audience ?? view.Audience) with
        {
            Id = view.Id < 0 ? next++ : view.Id,
            Places = [.. view.Places.Select(place => place with { TileId = ids[place.TileId] })],
        })];
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SaveViewAudiences(int dashboardId, IReadOnlyDictionary<int, SheetAudience> audiences, CancellationToken cancellationToken)
    {
        Views[dashboardId] = [.. (Views.GetValueOrDefault(dashboardId) ?? []).Select(view => WithAudience(view, audiences.GetValueOrDefault(view.Id) ?? view.Audience))];
        return Task.CompletedTask;
    }

    /// <summary>Gives a view another audience.</summary>
    /// <param name="view">The view.</param>
    /// <param name="audience">Who can see it.</param>
    /// <returns>The view with it.</returns>
    private static StoredView WithAudience(StoredView view, SheetAudience audience) =>
        view with { IsRestricted = audience.IsRestricted, Roles = audience.Roles, Users = audience.Users };

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredView>> ListViews(int dashboardId, CancellationToken cancellationToken) =>
        ViewsBroken ? throw new System.Text.Json.JsonException("The view is broken.") : Task.FromResult(Views.GetValueOrDefault(dashboardId) ?? []);

    /// <inheritdoc />
    public Task<IReadOnlyCollection<int>> ListRoles(int userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<int>>(Roles.GetValueOrDefault(userId) ?? []);

    /// <inheritdoc />
    public Task<bool> IsAdministrator(int userId, CancellationToken cancellationToken) => Task.FromResult(Administrators.Contains(userId));

    /// <summary>Stores a tile under a new ID.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The ID.</returns>
    private int Add(StoredTile tile)
    {
        int tileId = tiles.Count == 0 ? 1 : tiles.Keys.Max() + 1;
        tiles[tileId] = tile with { Placement = tile.Placement with { TileId = tileId } };
        return tileId;
    }

    /// <summary>Moves saved tiles.</summary>
    /// <param name="layout">The new places.</param>
    /// <returns>A completed task.</returns>
    public Task SaveLayout(IReadOnlyList<TilePlacement> layout)
    {
        foreach (var place in layout)
        {
            tiles[place.TileId] = tiles[place.TileId] with { Placement = place };
        }

        return Task.CompletedTask;
    }

    /// <summary>Changes a saved tile.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="title">The title.</param>
    /// <param name="description">The description.</param>
    /// <param name="view">The view JSON.</param>
    /// <param name="properties">The settings JSON.</param>
    /// <returns>A completed task.</returns>
    public Task SaveProperties(int tileId, string title, string? description, string? view, string? properties)
    {
        tiles[tileId] = tiles[tileId] with { Title = title, Description = description, View = view, Properties = properties };
        return Task.CompletedTask;
    }
}

/// <summary>Unsaved changes held in memory instead of the database.</summary>
internal sealed class FakeDrafts : IDraftStore
{
    private readonly Dictionary<(int DashboardId, int UserId), StoredDraft> drafts = [];

    /// <inheritdoc />
    public Task<StoredDraft?> Find(int dashboardId, int userId, CancellationToken cancellationToken) => Task.FromResult(drafts.GetValueOrDefault((dashboardId, userId)));

    /// <inheritdoc />
    public Task Save(int dashboardId, int userId, StoredDraft draft, CancellationToken cancellationToken)
    {
        drafts[(dashboardId, userId)] = draft;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task Remove(int dashboardId, int userId, CancellationToken cancellationToken)
    {
        drafts.Remove((dashboardId, userId));
        return Task.CompletedTask;
    }
}

/// <summary>The signed-in user of the administration.</summary>
internal sealed class FakeSignedIn : IAuthenticatedUserAccessor
{
    /// <summary>Gets or sets the user's ID; 0 for nobody.</summary>
    public int UserId { get; set; } = 42;

    /// <inheritdoc />
    public Task<AdminApplicationUser?> Get() => Task.FromResult<AdminApplicationUser?>(UserId == 0 ? null : new User(UserId));

    /// <summary>A user whose ID is set without Kentico's data layer, which needs a database.</summary>
    /// <param name="id">The ID.</param>
    private sealed class User(int id) : AdminApplicationUser
    {
        /// <inheritdoc />
        public override int UserID
        {
            get => id;
            set => throw new NotSupportedException();
        }
    }
}

/// <summary>Kentico's form engine, started once per test run without a database, as the settings rule check needs it.</summary>
internal static class KenticoForms
{
    private static readonly Lazy<IFormItemCollectionProvider> instance = new(() =>
    {
        // Kentico's form components need an HTTP context accessor, which only the web host registers; it must be in place before start-up.
        Service.Use(typeof(IHttpContextAccessor), new HttpContextAccessor());
        CMSApplication.PreInit(true);
        return Service.Resolve<IFormItemCollectionProvider>();
    });

    /// <summary>Gets Kentico's form item provider.</summary>
    public static IFormItemCollectionProvider Provider => instance.Value;
}

/// <summary>The channels a user may see everything in, by the user's and the channel's ID; none by default.</summary>
internal sealed class FakeChannels : IChannelAccess
{
    /// <summary>Gets the pairs of user and channel.</summary>
    public HashSet<(int UserId, int ChannelId)> Viewable { get; } = [];

    /// <summary>Gets the site's channels.</summary>
    public List<(int Id, ChannelType Type)> Channels { get; } = [];

    /// <inheritdoc />
    public Task<bool> CanViewAll(UserInfo user, int channelId) => Task.FromResult(Viewable.Contains((user.UserID, channelId)));

    /// <inheritdoc />
    public Task<bool> HasPermission(UserInfo user, int channelId, string permission) => Task.FromResult(true);

    /// <inheritdoc />
    public Task<IReadOnlyList<int>> GetChannels(ChannelType type) => Task.FromResult<IReadOnlyList<int>>([.. Channels.Where(channel => channel.Type == type).Select(channel => channel.Id)]);
}

/// <summary>The signed-in user's access: every permission of the Dashboards application the test doesn't take away, and the workspaces the test gives.</summary>
internal sealed class FakePermissions : IUIPermissionEvaluator, IWorkspacePermissionEvaluator, IApplicationPermissionEvaluator
{
    /// <summary>Gets the applications and workspace IDs the user has the View permission for.</summary>
    public HashSet<(Type Application, int WorkspaceId)> Viewable { get; } = [];

    /// <summary>Gets the permissions of the Dashboards application the user doesn't have.</summary>
    public HashSet<string> Denied { get; } = [];

    /// <inheritdoc />
    public Task<UIPermissionEvaluationResult> Evaluate(string permission) => Task.FromResult(new UIPermissionEvaluationResult(!Denied.Contains(permission)));

    /// <inheritdoc />
    public bool Evaluate(ApplicationPermissionEvaluationContext context) => !Denied.Contains(context.PermissionName);

    /// <inheritdoc />
    public Task<WorkspacePermissionEvaluationResult> Evaluate(string permission, Type applicationType, int workspaceId) =>
        Task.FromResult(new WorkspacePermissionEvaluationResult(permission == "View" && Viewable.Contains((applicationType, workspaceId))));
}

/// <summary>Users with the access the test gives them.</summary>
internal sealed class FakeAudience : IDashboardAudience
{
    private readonly Dictionary<int, (AudienceUser User, string[] Permissions, int[] Workspaces, bool OpensUsers)> users = [];

    /// <summary>Adds a user.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="name">The name.</param>
    /// <param name="permissions">The permissions of the Dashboards application.</param>
    /// <param name="workspaces">The IDs of the workspaces the user can view; none when null.</param>
    /// <param name="administrator">Whether the user is an administrator.</param>
    /// <param name="opensUsers">Whether the user may open the Users application.</param>
    /// <param name="email">The email address; none when null.</param>
    public void Add(int id, string name, string[] permissions, int[]? workspaces = null, bool administrator = false, bool opensUsers = false, string? email = null) =>
        users[id] = (new AudienceUser(id, name, administrator, email), permissions, workspaces ?? [], opensUsers);

    /// <summary>Gets or sets the permission whose check fails with an exception; none by default.</summary>
    public string? Broken { get; set; }

    /// <inheritdoc />
    public Task<IReadOnlyList<AudienceUser>> ListUsers(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AudienceUser>>([.. users.Values.Select(user => user.User)]);

    /// <inheritdoc />
    public Task<IReadOnlyList<ViewPerson>> ListRoles(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ViewPerson>>([new(7, "Sales"), new(8, "Marketing")]);

    /// <inheritdoc />
    public bool HasPermission(int userId, string permission) =>
        permission == Broken ? throw new InvalidOperationException("The permission check is broken.") : users[userId].Permissions.Contains(permission);

    /// <inheritdoc />
    public Task<bool> CanView(int userId, ReportWorkspace workspace) => Task.FromResult(users[userId].Workspaces.Contains(workspace is ReportChannel channel ? channel.ChannelId : workspace.WorkspaceId));

    /// <inheritdoc />
    public bool CanOpenUsers(int userId) => users[userId].OpensUsers;

    /// <inheritdoc />
    public string Describe(string permission) => permission;
}

/// <summary>Subscriptions held in memory, with the one-winner rule of the real table.</summary>
internal sealed class FakeSubscriptions : ISubscriptionStore
{
    /// <summary>Gets the subscriptions.</summary>
    public List<Subscription> Items { get; } = [];

    /// <summary>Gets or sets what a run waits for between reading the subscriptions and using them; nothing by default.</summary>
    public Func<Task> AfterList { get; set; } = () => Task.CompletedTask;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Subscription>> List(CancellationToken cancellationToken)
    {
        List<Subscription> read = [.. Items];
        await AfterList();
        return read;
    }

    /// <inheritdoc />
    public Task<Subscription?> Find(int dashboardId, int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Find(item => item.DashboardId == dashboardId && item.UserId == userId));

    /// <inheritdoc />
    public Task Save(Subscription subscription, CancellationToken cancellationToken)
    {
        Items.RemoveAll(item => item.DashboardId == subscription.DashboardId && item.UserId == subscription.UserId);
        Items.Add(subscription with { Id = subscription.UserId });
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task Remove(int dashboardId, int userId, CancellationToken cancellationToken)
    {
        Items.RemoveAll(item => item.DashboardId == dashboardId && item.UserId == userId);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> TryClaim(int subscriptionId, DateTime due, CancellationToken cancellationToken)
    {
        int index = Items.FindIndex(item => item.Id == subscriptionId && item.LastDue < due);
        if (index >= 0)
        {
            Items[index] = Items[index] with { LastDue = due };
        }

        return Task.FromResult(index >= 0);
    }
}

/// <summary>The site's email queue, held in memory.</summary>
internal sealed class FakeEmails : IEmailService
{
    /// <summary>Gets the queued emails.</summary>
    public List<EmailMessage> Queue { get; } = [];

    /// <summary>Gets or sets the address that can't be queued; none by default.</summary>
    public string? Refused { get; set; }

    /// <inheritdoc />
    public bool ProcessingConfigured => true;

    /// <inheritdoc />
    public Task SendEmail(EmailMessage message)
    {
        if (message.Recipients == Refused)
        {
            throw new InvalidOperationException("The queue refused the email.");
        }

        Queue.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>The test traffic rule held in memory instead of the database.</summary>
internal sealed class FakeTrafficRule : ITrafficRuleStore
{
    /// <summary>Gets or sets the rule's JSON; none by default.</summary>
    public string? Rule { get; set; }

    /// <inheritdoc />
    public Task<string?> Read(CancellationToken cancellationToken) => Task.FromResult(Rule);

    /// <inheritdoc />
    public Task Save(string rule, CancellationToken cancellationToken)
    {
        Rule = rule;
        return Task.CompletedTask;
    }
}

/// <summary>A clock stopped at one instant.</summary>
/// <param name="now">The instant; its offset is the server's time zone.</param>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Tests", now.Offset, "Tests", "Tests");

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}

/// <summary>A logger that keeps every entry.</summary>
/// <typeparam name="T">The category type.</typeparam>
internal sealed class ListLogger<T> : ILogger<T>
{
    /// <summary>Gets the entries in the order they were written.</summary>
    public List<(LogLevel Level, Exception? Exception, string Message, IReadOnlyList<KeyValuePair<string, object?>> State)> Entries { get; } = [];

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (Entries)
        {
            Entries.Add((logLevel, exception, formatter(state, exception), state as IReadOnlyList<KeyValuePair<string, object?>> ?? []));
        }
    }
}

/// <summary>The real service registration with the tile store, clock and logger replaced, for loading tiles.</summary>
internal sealed class LoaderHarness : IDisposable
{
    /// <summary>The date the clock reports as today.</summary>
    public static readonly DateOnly Today = new(2026, 6, 15);

    /// <summary>Kentico's Customer Data Platform options type, read by name so the tests don't reference its experimental API.</summary>
    private static readonly Type customerDataPlatformOptionsType =
        Type.GetType("CMS.ContactManagement.CustomerDataPlatformOptions, CMS.ContactManagement", throwOnError: true)!;

    private readonly ServiceProvider provider;

    /// <summary>The options instance the loader reads; changing it takes effect on the next load.</summary>
    private readonly object customerDataPlatformOptions = Activator.CreateInstance(customerDataPlatformOptionsType)!;

    /// <summary>Builds the services.</summary>
    /// <param name="configure">Sets the reporting options; null keeps the defaults.</param>
    /// <param name="now">The time and time zone of the server; 13:30 UTC on <see cref="Today"/> when null.</param>
    public LoaderHarness(Action<ReportingOptions>? configure = null, DateTimeOffset? now = null)
    {
        var services = new ServiceCollection().AddLogging().AddXperienceReporting(configure);
        services.AddSingleton<ITileStore>(Tiles);
        services.AddSingleton<IDraftStore>(new FakeDrafts());
        services.AddSingleton<ITrafficRuleStore>(TrafficRule);
        services.AddSingleton<IAuthenticatedUserAccessor>(SignedIn);
        services.AddSingleton<IDashboardAudience>(Audience);
        services.AddSingleton<IUIPermissionEvaluator>(Permissions);
        services.AddSingleton<IWorkspacePermissionEvaluator>(Permissions);
        services.AddSingleton<IApplicationPermissionEvaluator>(Permissions);
        services.AddSingleton<IChannelAccess>(Channels);
        services.AddSingleton<TimeProvider>(new FixedClock(now ?? new DateTimeOffset(Today, new TimeOnly(13, 30), TimeSpan.Zero)));
        services.AddSingleton<ILogger<TileLoader>>(Logger);
        services.AddSingleton<ILogger<TileExporter>>(ExportLogger);
        services.AddSingleton<ILogger<EmailReportSender>>(SenderLogger);
        services.AddSingleton<ISubscriptionStore>(Subscriptions);
        services.AddSingleton<IEmailService>(Emails);
        services.AddSingleton(Options.Create(new SystemEmailOptions { SendingDomain = "example.com", ServiceDomain = "admin.example.com" }));
        services.AddSingleton(Probe);
        services.AddSingleton(Source);
        services.AddSingleton(Sales);
        services.AddSingleton(Articles);
        services.AddSingleton(Placed);
        services.AddSingleton(Limits);
        services.AddSingleton(KenticoForms.Provider);

        // Only its choices read the database, and no test asks for them.
        services.AddSingleton(new Reporting.BuiltIn.ChannelFilter(null!));
        services.AddSingleton(Service.Resolve<IFormComponentMapper>());
        services.AddSingleton(
            typeof(IOptions<>).MakeGenericType(customerDataPlatformOptionsType),
            Activator.CreateInstance(typeof(OptionsWrapper<>).MakeGenericType(customerDataPlatformOptionsType), customerDataPlatformOptions)!);
        provider = services.BuildServiceProvider(validateScopes: true);
    }

    /// <summary>Gets or sets whether Customer Data Platform is on, starting from Kentico's default.</summary>
    public bool CustomerDataPlatform
    {
        get => (bool)customerDataPlatformOptionsType.GetProperty("Enabled")!.GetValue(customerDataPlatformOptions)!;
        set => customerDataPlatformOptionsType.GetProperty("Enabled")!.SetValue(customerDataPlatformOptions, value);
    }

    /// <summary>Gets the probe of <see cref="ProbeSource"/>.</summary>
    public SourceProbe Source { get; } = new();

    /// <summary>Gets the probe of <see cref="SalesSource"/>.</summary>
    public SalesProbe Sales { get; } = new();

    /// <summary>Gets what the placed source returns.</summary>
    public PlacedProbe Placed { get; } = new();

    /// <summary>Gets the probe of <see cref="ArticleSource"/>.</summary>
    public ArticleProbe Articles { get; } = new();

    /// <summary>Gets what each person is limited to.</summary>
    public LimitProbe Limits { get; } = new();

    /// <summary>Gets the services, for resolving the loader's collaborators in a scope.</summary>
    public IServiceProvider Services => provider;

    /// <summary>Gets the registry, as the picker reads it.</summary>
    public ReportRegistry Registry => provider.GetRequiredService<ReportRegistry>();

    /// <summary>Gets the administration's users.</summary>
    public FakeAudience Audience { get; } = new();

    /// <summary>Gets the signed-in user.</summary>
    public FakeSignedIn SignedIn { get; } = new();

    /// <summary>Gets the signed-in user's access.</summary>
    public FakePermissions Permissions { get; } = new();

    /// <summary>Gets the access to channels.</summary>
    public FakeChannels Channels { get; } = new();

    /// <summary>Gets the stored tiles.</summary>
    public FakeTiles Tiles { get; } = new();

    /// <summary>Gets the site's test traffic rule.</summary>
    public FakeTrafficRule TrafficRule { get; } = new();

    /// <summary>Gets the probe of <see cref="ProbeWidget"/>.</summary>
    public WidgetProbe Probe { get; } = new();

    /// <summary>Gets the subscriptions to emailed dashboards.</summary>
    public FakeSubscriptions Subscriptions { get; } = new();

    /// <summary>Gets the email queue.</summary>
    public FakeEmails Emails { get; } = new();

    /// <summary>Gets the log of the email reports.</summary>
    public ListLogger<EmailReportSender> SenderLogger { get; } = new();

    /// <summary>Gets the log of the exports.</summary>
    public ListLogger<TileExporter> ExportLogger { get; } = new();

    /// <summary>Gets the loader's log.</summary>
    public ListLogger<TileLoader> Logger { get; } = new();

    /// <summary>Gives a user with every permission and access to every workspace.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <returns>The user.</returns>
    public static ReportViewer AllowedAll(int userId = 42) => new(userId, _ => Task.FromResult(true), _ => Task.FromResult(true));

    /// <summary>Gets or sets the permissions of other applications the user has when a load or export names none, as "application permission"; null for someone who gets no single records.</summary>
    public string[]? Applications { get; set; }

    /// <summary>Gets or sets whether the user may view a workspace or channel, when a load gives no IDs; none by default.</summary>
    public Func<ReportWorkspace, bool> CanView { get; set; } = _ => false;

    /// <summary>Loads a tile in a new scope, as one page command would.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="dashboardId">The dashboard of the URL.</param>
    /// <param name="from">First day; a week before <see cref="Today"/> when null.</param>
    /// <param name="to">Last day; <see cref="Today"/> when null.</param>
    /// <param name="filters">The client's filter values; none when null.</param>
    /// <param name="permitted">Whether the user has the probes' permission.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="viewable">The IDs of the workspaces the user can view; none when null.</param>
    /// <param name="unsaved">Whether to load the tile as one the user just added and nobody saved yet.</param>
    /// <param name="viewId">The view the user opened; null when none is named.</param>
    /// <param name="applications">The permissions of other applications the user has, as "application permission"; null for someone who can't list records at all.</param>
    /// <param name="recordsKey">The key of the records to load; null for the tile.</param>
    /// <returns>The outcome.</returns>
    public async Task<TileOutcome> Load(int tileId = 1, int dashboardId = 1, DateOnly? from = null, DateOnly? to = null,
        Dictionary<string, IReadOnlyList<string>>? filters = null, bool permitted = true, bool canUpdate = true, int[]? viewable = null, bool unsaved = false, int? viewId = null,
        string[]? applications = null, string? recordsKey = null)
    {
        var draft = unsaved && await Tiles.Find(tileId, CancellationToken.None) is { } tile ? tile with { Placement = tile.Placement with { TileId = -tileId } } : null;
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(
            dashboardId,
            tileId,
            new ReportViewer(
                SignedIn.UserId,
                permission => Task.FromResult(permitted && permission == "Tests.Secret"),
                workspace => Task.FromResult(viewable?.Contains(workspace.WorkspaceId) ?? CanView(workspace)),
                (applications ?? Applications) is not { } granted ? null : (application, permission, _) => Task.FromResult(granted.Contains($"{application} {permission}"))),
            from ?? Today.AddDays(-6),
            to ?? Today,
            filters ?? [],
            canUpdate,
            CancellationToken.None,
            draft: draft,
            viewId: viewId,
            recordsKey: recordsKey);
    }

    /// <summary>Exports tile 1 of dashboard 1 for the last 7 days in a new scope, as one page command of user 42 would.</summary>
    /// <param name="permissions">The user's permissions.</param>
    /// <returns>The file, or why there is none.</returns>
    public Task<ExportResult> Export(params string[] permissions) => ExportIn(null, permissions);

    /// <summary>Exports like <see cref="Export"/>, for a browser in a time zone.</summary>
    /// <param name="timeZone">The zone's identifier; null for none sent.</param>
    /// <param name="permissions">The user's permissions.</param>
    /// <returns>The file, or why there is none.</returns>
    public async Task<ExportResult> ExportIn(string? timeZone, params string[] permissions)
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<TileExporter>().Export(1, 1, Today.AddDays(-6), Today, new Dictionary<string, IReadOnlyList<string>>(),
            new ReportViewer(42, permission => Task.FromResult(permissions.Contains(permission)), _ => Task.FromResult(false),
                Applications is null ? null : (application, permission, _) => Task.FromResult(Applications.Contains($"{application} {permission}"))), CancellationToken.None, timeZone: timeZone);
    }

    /// <summary>Sends the due email reports in a new scope, as one run of the scheduled task would.</summary>
    /// <returns>A task that completes when the run is over.</returns>
    public async Task SendDue()
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<EmailReportSender>().SendDue(CancellationToken.None);
    }

    /// <summary>Runs one change of a subscription in a new scope, as one page command would.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The change's answer.</returns>
    public async Task<string?> OnSubscriptions(Func<EmailSubscriptions, Task<string?>> change)
    {
        using var scope = provider.CreateScope();
        return await change(scope.ServiceProvider.GetRequiredService<EmailSubscriptions>());
    }

    /// <inheritdoc />
    public void Dispose() => provider.Dispose();
}
