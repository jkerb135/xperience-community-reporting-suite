using System.ComponentModel;

using CMS.Membership;

using Kentico.Xperience.Admin.Base.Internal;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Assistant;

namespace XperienceCommunity.Reporting.Aira;

/// <summary>
/// The tools AIRA offers the dashboard analyst. Kentico checks the permissions on each against the signed-in user before it runs; the functions
/// check them again. Each call has services of its own, because AIRA keeps this object for a whole answer.
/// </summary>
/// <param name="scopes">Creates the services of a call.</param>
internal sealed class DashboardAnalystTools(IServiceScopeFactory scopes)
{
    /// <summary>The name of the tool that writes, which needs the user's approval.</summary>
    public const string CreateDashboardName = "create_dashboard";

    /// <summary>Lists the user's dashboards and tiles.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The dashboards.</returns>
    [AiraTool("list_dashboards")]
    [DisplayName("List dashboards")]
    [RequiresAppPermission(DashboardsApplication.IDENTIFIER, SystemPermissions.VIEW)]
    [Description("Lists the report dashboards the user can open, with the tiles on each. Gives no numbers; read_tile does, for tiles where readable is true.")]
    public Task<AnalystDashboards> ListDashboards(CancellationToken cancellationToken) =>
        Run(functions => functions.ListDashboards(cancellationToken));

    /// <summary>Reads a tile's numbers.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="from">First day.</param>
    /// <param name="to">Last day.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The numbers, or why there are none.</returns>
    [AiraTool("read_tile")]
    [DisplayName("Read a dashboard tile")]
    [RequiresAppPermission(DashboardsApplication.IDENTIFIER, SystemPermissions.VIEW)]
    [Description("Reads the numbers of one dashboard tile for a range of days, both included. Where filters is set, the numbers are only of that part of the data: say so. To compare two periods, call it once for each. "
        + "Percent values are fractions: 0.25 is 25 %. Durations are seconds. totals holds the sum of each line, when its numbers can be added up.")]
    public Task<AnalystReading> ReadTile(
        [Description("tileId from list_dashboards.")] int tileId,
        [Description("First day, as yyyy-MM-dd.")] DateOnly from,
        [Description("Last day, as yyyy-MM-dd; not after today.")] DateOnly to,
        CancellationToken cancellationToken) =>
        Run(functions => functions.ReadTile(tileId, from, to, cancellationToken));

    /// <summary>Lists what a new dashboard can show.</summary>
    /// <returns>The data sources and widgets.</returns>
    [AiraTool("list_components")]
    [DisplayName("List data sources and widgets")]
    [RequiresAppPermission(DashboardsApplication.IDENTIFIER, SystemPermissions.VIEW)]
    [Description("Lists the data sources and widgets a new dashboard can show, with their measures, fields and views. Call it before create_dashboard. Gives no numbers.")]
    public Task<IReadOnlyList<AssistantComponent>> ListComponents() => Run(functions => functions.ListComponents());

    /// <summary>Creates a dashboard, after the user approved it.</summary>
    /// <param name="name">The dashboard's name.</param>
    /// <param name="defaultRangeDays">The days it opens with.</param>
    /// <param name="tiles">The tiles.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new dashboard's address, or what was wrong.</returns>
    [AiraTool(CreateDashboardName)]
    [DisplayName("Create a dashboard")]
    [RequiresAppPermission(DashboardsApplication.IDENTIFIER, SystemPermissions.VIEW)]
    [RequiresAppPermission(DashboardsApplication.IDENTIFIER, SystemPermissions.CREATE)]
    [Description("Creates a new dashboard; the user is asked to approve first. Can't change or delete an existing one. When it answers with problems, nothing was created.")]
    public Task<AnalystCreation> CreateDashboard(
        [Description("The name people see, at most 200 characters.")] string name,
        [Description("The days it opens with: 7, 30 or 90.")] int defaultRangeDays,
        [Description("1 to 12 tiles in reading order. They are placed automatically.")] IReadOnlyList<AnalystNewTile> tiles,
        CancellationToken cancellationToken) =>
        Run(functions => functions.CreateDashboard(name, defaultRangeDays, tiles, cancellationToken));

    /// <summary>Runs a call with services of its own.</summary>
    /// <typeparam name="T">What the call gives.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>Its answer.</returns>
    private async Task<T> Run<T>(Func<DashboardAnalystFunctions, Task<T>> call)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<DashboardAnalystFunctions>());
    }
}
