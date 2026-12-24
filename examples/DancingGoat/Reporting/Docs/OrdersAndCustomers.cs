#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;

[assembly: RegisterReportWidget<OrdersAndCustomersWidget>(
    "DancingGoat.OrdersAndCustomers",
    "Orders and new customers",
    Description = "This tile shows the orders placed each week next to the new customers.",
    IconName = Icons.Graph,
    DefaultWidth = 6,
    DefaultHeight = 4)]

namespace DancingGoat.Reporting.Docs;

// docs:start orders-and-customers-widget
/// <summary>Orders and new customers per week on one chart, from two queries that the library shapes together.</summary>
/// <param name="orders">Reads orders.</param>
/// <param name="customers">Reads customers.</param>
public sealed class OrdersAndCustomersWidget(IInfoProvider<OrderInfo> orders, IInfoProvider<CustomerInfo> customers) : ReportWidget
{
    /// <summary>Loads the dates of the range's orders and new customers, and shows them per week. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Two lines, or the no-data message when there are neither orders nor customers.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var from = context.From.ToDateTime(TimeOnly.MinValue);
        var to = context.To.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var placed = await orders.Get()
            .Columns(nameof(OrderInfo.OrderCreatedWhen))
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), from)
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), to)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        var created = await customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), from)
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), to)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        // Both queries become the same kind of row, so one chart can count them.
        var rows = placed.Select(order => new StoreEvent(order.OrderCreatedWhen, Orders: 1, Customers: 0))
            .Concat(created.Select(customer => new StoreEvent(customer.CustomerCreatedWhen, Orders: 0, Customers: 1)));

        return ReportData.From(rows, source => source
                .TimeDimension("When", "Date", row => row.When)
                .Sum("Orders", "Orders", row => row.Orders, ReportFormat.Number)
                .Sum("Customers", "New customers", row => row.Customers, ReportFormat.Number))
            .Show(ReportView.Line(["Orders", "Customers"], ReportGrain.Week), context);
    }

    /// <summary>One order or one new customer.</summary>
    /// <param name="When">When it was created.</param>
    /// <param name="Orders">1 for an order, otherwise 0.</param>
    /// <param name="Customers">1 for a customer, otherwise 0.</param>
    private sealed record StoreEvent(DateTime When, int Orders, int Customers);
}
// docs:end orders-and-customers-widget
