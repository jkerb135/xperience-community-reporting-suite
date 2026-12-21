using CMS.DataEngine;
using CMS.Scheduler;
using CMS.Scheduler.Internal;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.EmailReports;

[assembly: RegisterScheduledTask(EmailReportTask.Identifier, typeof(EmailReportTask))]

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Sends the dashboards people subscribed to, for every subscription that is due when Kentico's scheduler runs it.</summary>
/// <param name="scopes">Gives the scope the reports are loaded in; the scheduler has none.</param>
internal sealed class EmailReportTask(IServiceScopeFactory scopes) : IScheduledTask
{
    /// <summary>The identifier of the task, and the code name of its configuration.</summary>
    public const string Identifier = "XperienceCommunity.Reporting.EmailReports";

    private const int EveryMinutes = 15;

    /// <summary>Sends the due reports.</summary>
    /// <param name="task">The configuration that is running.</param>
    /// <param name="cancellationToken">Canceled when an administrator stops the task or the site shuts down.</param>
    /// <returns>What was done, for the Scheduled tasks application.</returns>
    public async Task<ScheduledTaskExecutionResult> Execute(ScheduledTaskConfigurationInfo task, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();

        // Not registered on a site that references the library without calling AddXperienceReporting.
        return scope.ServiceProvider.GetService<EmailReportSender>() is { } sender
            ? new ScheduledTaskExecutionResult(await sender.SendDue(cancellationToken))
            : ScheduledTaskExecutionResult.Success;
    }

    /// <summary>
    /// Writes the task's configuration when there is none, so an administrator who disabled it or changed its interval keeps their change.
    /// Kentico doesn't keep the name unique: call it under a lock.
    /// </summary>
    /// <param name="configurations">Reads and writes task configurations.</param>
    public static void EnsureConfiguration(IInfoProvider<ScheduledTaskConfigurationInfo> configurations)
    {
        if (configurations.Get().WhereEquals(nameof(ScheduledTaskConfigurationInfo.ScheduledTaskConfigurationName), Identifier).Any())
        {
            return;
        }

        var interval = new TaskInterval
        {
            Period = SchedulingHelper.PERIOD_MINUTE,
            Every = EveryMinutes,
            StartTime = DateTime.Now,
            BetweenStart = DateTime.Today,
            BetweenEnd = DateTime.Today.AddDays(1).AddSeconds(-1),
            Days = [.. Enum.GetValues<DayOfWeek>()],
        };
        configurations.Set(new ScheduledTaskConfigurationInfo
        {
            ScheduledTaskConfigurationName = Identifier,
            ScheduledTaskConfigurationDisplayName = "Report dashboards by email",
            ScheduledTaskConfigurationScheduledTaskIdentifier = Identifier,
            ScheduledTaskConfigurationEnabled = true,
            ScheduledTaskConfigurationInterval = SchedulingHelper.EncodeInterval(interval),
            ScheduledTaskConfigurationNextRunTime = SchedulingHelper.GetFirstRunTime(interval),

            // The column allows no null.
            ScheduledTaskConfigurationData = string.Empty,

            // Keeps the configuration out of continuous integration, where a restore from files without it would delete it.
            ScheduledTaskConfigurationCreatedDynamically = true,
        });
    }
}
