using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Stored tiles held in memory instead of the database.</summary>
internal sealed class FakeTiles : ITileStore
{
    private readonly Dictionary<int, StoredTile> tiles = [];

    /// <summary>Stores a tile of <see cref="ProbeWidget"/> unless another widget is given.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="dashboardId">The dashboard it belongs to.</param>
    /// <param name="properties">The settings JSON.</param>
    /// <param name="widget">The widget identifier.</param>
    public void Add(int tileId, int dashboardId = 1, string? properties = null, string widget = "Tests.Probe") =>
        tiles[tileId] = new StoredTile(dashboardId, widget, properties);

    /// <inheritdoc />
    public Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken) => Task.FromResult(tiles.GetValueOrDefault(tileId));
}

/// <summary>A clock stopped at one instant.</summary>
/// <param name="now">The instant.</param>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now;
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

    private readonly ServiceProvider provider;

    /// <summary>Builds the services.</summary>
    /// <param name="configure">Sets the reporting options; null keeps the defaults.</param>
    public LoaderHarness(Action<ReportingOptions>? configure = null)
    {
        var services = new ServiceCollection().AddXperienceReporting(configure);
        services.AddSingleton<ITileStore>(Tiles);
        services.AddSingleton<TimeProvider>(new FixedClock(new DateTimeOffset(Today, new TimeOnly(13, 30), TimeSpan.Zero)));
        services.AddSingleton<ILogger<TileLoader>>(Logger);
        services.AddSingleton(Probe);
        provider = services.BuildServiceProvider(validateScopes: true);
    }

    /// <summary>Gets the stored tiles.</summary>
    public FakeTiles Tiles { get; } = new();

    /// <summary>Gets the probe of <see cref="ProbeWidget"/>.</summary>
    public WidgetProbe Probe { get; } = new();

    /// <summary>Gets the loader's log.</summary>
    public ListLogger<TileLoader> Logger { get; } = new();

    /// <summary>Loads a tile in a new scope, as one page command would.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="dashboardId">The dashboard of the URL.</param>
    /// <param name="from">First day; a week before <see cref="Today"/> when null.</param>
    /// <param name="to">Last day; <see cref="Today"/> when null.</param>
    /// <param name="filters">The client's filter values; none when null.</param>
    /// <param name="permitted">Whether the user has the probe widget's permission.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <returns>The outcome.</returns>
    public async Task<TileOutcome> Load(int tileId = 1, int dashboardId = 1, DateOnly? from = null, DateOnly? to = null,
        Dictionary<string, string?>? filters = null, bool permitted = true, bool canUpdate = true)
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<TileLoader>().Load(
            dashboardId,
            tileId,
            from ?? Today.AddDays(-6),
            to ?? Today,
            filters ?? [],
            permission => Task.FromResult(permitted && permission == "Tests.Secret"),
            canUpdate,
            CancellationToken.None);
    }

    /// <inheritdoc />
    public void Dispose() => provider.Dispose();
}
