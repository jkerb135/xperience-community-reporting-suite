#nullable enable

using System.Threading;
using System.Threading.Tasks;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

// docs:start store-dashboard
/// <summary>Creates the dashboard the store team starts with.</summary>
/// <param name="provisioner">Creates dashboards in code.</param>
public sealed class StoreDashboard(DashboardProvisioner provisioner)
{
    /// <summary>Creates the Store dashboard, unless it exists. Writes to the database.</summary>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>The dashboard's ID and whether it was created now.</returns>
    public Task<DashboardProvisionResult> Create(CancellationToken cancellationToken) =>
        provisioner.Ensure(
            new DashboardDefinition("DancingGoat.Store", "Store",
            [
                // Data source tiles: a view, and optionally the data source's settings.
                new("DancingGoat.Orders", "Revenue", 0, 0, 4, 3) { View = ReportView.Number("Revenue", compare: true) },
                new("DancingGoat.Orders", "Large orders by status", 4, 0, 8, 3)
                {
                    View = ReportView.Line("Orders", splitBy: "Status", ReportGrain.Week),
                    Properties = new OrdersSettings { OnlyLargeOrders = true, MinimumTotal = 100 },
                },

                // A custom widget tile: no view, optionally the widget's properties.
                new("DancingGoat.CartsAndOrders", "Carts and orders", 0, 3, 6, 4)
                {
                    Description = "This tile counts the carts changed in this period, including ones that became orders.",
                    Properties = new CartsAndOrdersProperties { Donut = true },
                },
            ])
            {
                DefaultRangeDays = 90,

                // What people can choose in the Filters panel; without it, only selecting a chart item filters.
                Filters = [PaymentMethodFilter.Identifier],
            },
            cancellationToken);
}
// docs:end store-dashboard
