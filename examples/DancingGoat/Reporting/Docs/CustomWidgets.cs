#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;
using CMS.DataEngine.Query;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

// docs:start carts-and-orders-registration
[assembly: RegisterReportWidget<CartsAndOrdersWidget>(
    "DancingGoat.CartsAndOrders",
    "Carts and orders",
    Description = "Shopping carts changed in the range next to the orders placed and fulfilled.",
    IconName = Icons.Funnel,
    DefaultWidth = 6,
    DefaultHeight = 4)]
// docs:end carts-and-orders-registration

namespace DancingGoat.Reporting.Docs;

// docs:start carts-and-orders-widget
/// <summary>The properties marketers set on a Carts and orders tile.</summary>
public sealed class CartsAndOrdersProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets whether the tile draws a donut instead of bars.</summary>
    [CheckBoxComponent(Label = "Show as a donut")]
    public bool Donut { get; set; }
}

/// <summary>
/// Three counts from two tables that no single data source describes: carts changed in the range, orders placed, and orders fulfilled.
/// </summary>
/// <param name="carts">Reads shopping carts.</param>
/// <param name="orders">Reads orders.</param>
/// <param name="statuses">Reads order statuses.</param>
public sealed class CartsAndOrdersWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders, IInfoProvider<OrderStatusInfo> statuses)
    : ReportWidget<CartsAndOrdersProperties>
{
    /// <summary>Counts carts and orders in the selected range. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Three bars or slices, or the no-data message when all three counts are 0.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CartsAndOrdersProperties properties, CancellationToken cancellationToken)
    {
        // Whole UTC days: from the first day, up to but not including the day after the last.
        var from = context.From.ToDateTime(TimeOnly.MinValue);
        var to = context.To.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var cartCount = await carts.Get()
            .WhereGreaterOrEquals(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), from)
            .WhereLessThan(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), to)
            .GetCountAsync(cancellationToken);
        var placed = orders.Get()
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), from)
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), to);
        var orderCount = await placed.GetCountAsync(cancellationToken);
        var fulfilledCount = await placed
            .WhereIn(nameof(OrderInfo.OrderOrderStatusID), statuses.Get()
                .WhereEquals(nameof(OrderStatusInfo.OrderStatusName), "Fulfilled")
                .Column(nameof(OrderStatusInfo.OrderStatusID)))
            .GetCountAsync(cancellationToken);

        if (cartCount + orderCount == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new BreakdownResult(
            [new("Carts changed", cartCount), new("Orders placed", orderCount), new("Orders fulfilled", fulfilledCount)],
            ReportFormat.Number,
            properties.Donut ? BreakdownDisplay.Donut : BreakdownDisplay.Bar);
    }
}
// docs:end carts-and-orders-widget
