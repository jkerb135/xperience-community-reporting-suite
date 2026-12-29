using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Traffic;

/// <summary>Reads, tries out and saves the site's test traffic rule. Who may do so is the caller's to check.</summary>
/// <param name="store">Stores the rule.</param>
/// <param name="registry">Describes the activities, whose dimensions are the fields.</param>
/// <param name="services">The request's scope; creates the data source and its extenders.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="options">The time a query may take, and the longest range.</param>
/// <param name="logger">Receives failures and fields that are gone; never values.</param>
internal sealed partial class TrafficRules(ITrafficRuleStore store, ReportRegistry registry, IServiceProvider services, TimeProvider timeProvider,
    CustomerDataPlatformDetector customerDataPlatform, IOptions<ReportingOptions> options, ILogger<TrafficRules> logger)
{
    /// <summary>How many days, up to today, the effect of a rule is counted over.</summary>
    public const int EffectDays = 30;

    /// <summary>Gets the data source the rule is written for.</summary>
    private ReportComponentRegistration Activities => registry.FindComponent(ActivitiesSource.Identifier)!;

    /// <summary>Finds the rule for a data source or widget.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The rule; null when there is none, or it doesn't apply to the component.</returns>
    /// <exception cref="JsonException">When the stored rule can't be read. Numbers must not be shown then, because they would include test traffic.</exception>
    public async Task<TrafficRule?> FindFor(ReportComponentRegistration component, CancellationToken cancellationToken) =>
        component.LeavesOutTestTraffic ? TrafficRule.Parse(await store.Read(cancellationToken)) : null;

    /// <summary>Logs the rule's fields that the data source doesn't have, whose conditions match nothing.</summary>
    /// <param name="rule">The rule; null for none.</param>
    /// <param name="component">The data source.</param>
    public void WarnOfMissingFields(TrafficRule? rule, ReportComponentRegistration component)
    {
        foreach (string field in (rule?.Groups ?? []).SelectMany(group => group.Conditions).Select(condition => condition.Field)
            .Where(field => component.Schema!.FindOffered(field) is null).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            FieldMissing(logger, field, component.Identifier);
        }
    }

    /// <summary>Reads what the editor of the rule starts with.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The fields and the stored rule.</returns>
    public async Task<TrafficRuleEditor> Open(CancellationToken cancellationToken)
    {
        var fields = Activities.Schema!.Fields.Where(field => field.OfferedAs is not null)
            .Select(field => new TrafficRuleField(field.Filter!, field.DisplayName, HasText: field.Labels is null)).ToList();
        try
        {
            return new TrafficRuleEditor(fields, TrafficRule.Parse(await store.Read(cancellationToken))?.ToJson(), IsReadable: true);
        }
        catch (JsonException exception)
        {
            RuleUnreadable(logger, exception);
            return new TrafficRuleEditor(fields, null, IsReadable: false);
        }
    }

    /// <summary>Lists the values of a field in all activities, also in those the rule leaves out: a site already left out must stay in the list.</summary>
    /// <param name="field">The field's identifier, from the client.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The values by name, without the choice for activities that have none; null when the field is gone or they couldn't be read.</returns>
    public async Task<IReadOnlyList<ReportFilterOption>?> ListChoices(string field, CancellationToken cancellationToken)
    {
        if (Activities.Schema!.FindOffered(field) is not { } dimension)
        {
            return null;
        }

        using var timeout = StartTimeout(cancellationToken);
        try
        {
            var found = await ReportViews.FilterOptions(CreateSource(), Activities.Schema, dimension, null, Context(null, ReportContext.AllDates), FieldFilter.MaxChoices, timeout.Token)
                .WaitAsync(timeout.Token);
            return [.. found.Where(option => option.Value != ReportViews.NoValue).DistinctBy(option => option.Value, StringComparer.OrdinalIgnoreCase)
                .OrderBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase)];
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            QueryFailed(logger, exception);
            return null;
        }
    }

    /// <summary>Counts the activities of the last <see cref="EffectDays"/> days and those a rule would leave out.</summary>
    /// <param name="json">The rule, from the client; blank for none.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The numbers, or why there are none.</returns>
    public async Task<TrafficEffect> Count(string? json, CancellationToken cancellationToken)
    {
        if (!TryParse(json, out var rule))
        {
            return new TrafficEffect(0, 0, ReportingText.Get("testtraffic.incomplete"));
        }

        var (effect, isTimeout) = await TryCount(rule, cancellationToken);
        return effect ?? new TrafficEffect(0, 0, ReportingText.Get(isTimeout ? "testtraffic.slow" : "testtraffic.failed"));
    }

    /// <summary>Saves the rule, after a query with it worked: one that SQL Server refuses would break every tile of the activities.</summary>
    /// <param name="json">The rule, from the client; blank for none.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Why it wasn't saved; null when it was.</returns>
    public async Task<string?> Save(string? json, CancellationToken cancellationToken)
    {
        if (!TryParse(json, out var rule))
        {
            return ReportingText.Get("testtraffic.incomplete");
        }

        // A slow count says nothing against the rule, so only a query that failed refuses it.
        if (rule is not null && await TryCount(rule, cancellationToken) is { Effect: null, IsTimeout: false })
        {
            return ReportingText.Get("testtraffic.failed");
        }

        await store.Save(rule?.ToJson() ?? string.Empty, cancellationToken);
        return null;
    }

    /// <summary>Counts with and without a rule.</summary>
    /// <param name="rule">The rule; null for none.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then this throws.</param>
    /// <returns>The numbers; without them, whether the time was up or a query failed.</returns>
    private async Task<(TrafficEffect? Effect, bool IsTimeout)> TryCount(TrafficRule? rule, CancellationToken cancellationToken)
    {
        using var timeout = StartTimeout(cancellationToken);
        try
        {
            int[] counts = await Task.WhenAll(Read(null), Read(rule)).WaitAsync(timeout.Token);
            return (new TrafficEffect(counts[0] - counts[1], counts[0], null), false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            QueryFailed(logger, exception);
            return (null, timeout.IsCancellationRequested);
        }

        async Task<int> Read(TrafficRule? applied)
        {
            var query = new ReportQuery(Context(applied, null), ReportQueryKind.Rows, [], [], [], null, 1) { IsCount = true };
            return Convert.ToInt32((await CreateSource().QueryWithSettings(query, null, timeout.Token)).Rows[0][0], CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Reads a rule from the client.</summary>
    /// <param name="json">The JSON.</param>
    /// <param name="rule">The rule; null for none.</param>
    /// <returns>False when it is incomplete.</returns>
    private static bool TryParse(string? json, out TrafficRule? rule)
    {
        try
        {
            rule = TrafficRule.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            rule = null;
            return false;
        }
    }

    /// <summary>Creates the data source.</summary>
    /// <returns>The data source, scoped to the request.</returns>
    private ReportDataSource CreateSource() => (ReportDataSource)services.GetRequiredService(Activities.ComponentType);

    /// <summary>Gives the context of a query over the last <see cref="EffectDays"/> days or all dates, without filters.</summary>
    /// <param name="rule">The rule to apply; null for none.</param>
    /// <param name="date">What <see cref="ReportContext.Date"/> holds.</param>
    /// <returns>The context.</returns>
    private ReportContext Context(TrafficRule? rule, string? date)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        TileSettings.TryRead(null, Activities, out var settings);
        return new ReportContext(today.AddDays(1 - EffectDays), today, new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform.IsEnabled)
        {
            Date = date,
            Extenders = Activities.CreateExtenders(services, settings),
            TestTraffic = rule,
        };
    }

    /// <summary>Gives a query the time a tile has.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The source of the token, to be disposed.</returns>
    private CancellationTokenSource StartTimeout(CancellationToken cancellationToken)
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        return timeout;
    }

    /// <summary>Logs a field of the rule that the data source no longer has.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="field">The field's identifier.</param>
    /// <param name="identifier">The data source.</param>
    [LoggerMessage(EventId = 50, EventName = "TRAFFIC_FIELD_MISSING", Level = LogLevel.Warning,
        Message = "The test traffic rule names the field {Field}, which data source {Identifier} doesn't have, so its condition leaves nothing out.")]
    private static partial void FieldMissing(ILogger logger, string field, string identifier);

    /// <summary>Logs a stored rule that can't be read.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What is wrong with it.</param>
    [LoggerMessage(EventId = 51, EventName = "TRAFFIC_RULE_UNREADABLE", Level = LogLevel.Error, Message = "The stored test traffic rule can't be read. Tiles of activities show an error until it is replaced.")]
    private static partial void RuleUnreadable(ILogger logger, Exception exception);

    /// <summary>Logs a query of the rule's editor that failed or took too long.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    [LoggerMessage(EventId = 52, EventName = "TRAFFIC_QUERY_FAILED", Level = LogLevel.Warning, Message = "A query for the editor of the test traffic rule failed.")]
    private static partial void QueryFailed(ILogger logger, Exception exception);
}

/// <summary>A field conditions can use.</summary>
/// <param name="Identifier">The identifier a condition stores.</param>
/// <param name="Name">The name in the user's language.</param>
/// <param name="HasText">Whether the name of its values is in the database, so that conditions can compare a part of it.</param>
internal sealed record TrafficRuleField(string Identifier, string Name, bool HasText);

/// <summary>What the editor of the rule starts with.</summary>
/// <param name="Fields">The fields.</param>
/// <param name="Rule">The stored rule as JSON; null for none or one that can't be read.</param>
/// <param name="IsReadable">False when a rule is stored that can't be read.</param>
internal sealed record TrafficRuleEditor(IReadOnlyList<TrafficRuleField> Fields, string? Rule, bool IsReadable);

/// <summary>What a rule leaves out.</summary>
/// <param name="LeftOut">The activities it leaves out.</param>
/// <param name="Total">All activities.</param>
/// <param name="Problem">Why there are no numbers; null when there are.</param>
internal sealed record TrafficEffect(int LeftOut, int Total, string? Problem);
