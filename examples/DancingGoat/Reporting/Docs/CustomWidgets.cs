#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;
using CMS.DataEngine.Query;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.DigitalCommerce.UIPages;

using XperienceCommunity.Reporting;

// docs:start carts-and-orders-registration
[assembly: RegisterReportWidget<CartsAndOrdersWidget>(
    "DancingGoat.CartsAndOrders",
    "Carts and orders",
    Description = "This tile shows the shopping carts changed in the range next to the orders placed and fulfilled.",
    IconName = Icons.Funnel,
    DefaultWidth = 6,
    DefaultHeight = 4)]
// docs:end carts-and-orders-registration

[assembly: RegisterReportWidget<CartsAndOrdersByMonthWidget>(
    "DancingGoat.CartsAndOrdersByMonth",
    "Carts and orders by month",
    Description = "This tile shows the shopping carts changed in each month next to the orders placed.",
    IconName = Icons.Graph,
    DefaultWidth = 6,
    DefaultHeight = 4)]

// docs:start revenue-note-registration
[assembly: RegisterReportWidget<RevenueNoteWidget>(
    "DancingGoat.RevenueNote",
    "How revenue is counted",
    Description = "This tile explains what the revenue figures include.",
    IconName = Icons.Paragraph,
    CacheMinutes = 0,
    IsStatic = true)]
// docs:end revenue-note-registration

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
[RecordsPermission(OrdersApplication.IDENTIFIER)]
public sealed class CartsAndOrdersWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders, IInfoProvider<OrderStatusInfo> statuses)
    : ReportWidget<CartsAndOrdersProperties>
{
    /// <summary>The records key of the orders placed.</summary>
    private const string Placed = "placed";

    /// <summary>The records key of the orders fulfilled.</summary>
    private const string Fulfilled = "fulfilled";

    /// <summary>Counts carts and orders in the selected range. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Three bars or slices, or the no-data message when all three counts are 0.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CartsAndOrdersProperties properties, CancellationToken cancellationToken)
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var from = context.From.ToDateTime(TimeOnly.MinValue);
        var to = context.To.AddDays(1).ToDateTime(TimeOnly.MinValue);

        int cartCount = await carts.Get()
            .WhereGreaterOrEquals(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), from)
            .WhereLessThan(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), to)
            .GetCountAsync(cancellationToken);
        int orderCount = await Orders(context, onlyFulfilled: false).GetCountAsync(cancellationToken);
        int fulfilledCount = await Orders(context, onlyFulfilled: true).GetCountAsync(cancellationToken);

        if (cartCount + orderCount == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new BreakdownResult(
            [
                // No key, so no records: people who can view orders can't open carts anywhere in the administration.
                new("Carts changed", cartCount),
                new("Orders placed", orderCount) { RecordsKey = Placed },
                new("Orders fulfilled", fulfilledCount) { RecordsKey = Fulfilled },
            ],
            ReportFormat.Number,
            properties.Donut ? BreakdownDisplay.Donut : BreakdownDisplay.Bar);
    }

    /// <summary>Lists the orders of a bar. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="recordsKey">The bar's key.</param>
    /// <param name="properties">Not used: the donut has the same orders.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The orders, newest first, with one row more than a table shows when there are others.</returns>
    /// <exception cref="ArgumentException">When the key isn't one the widget gave.</exception>
    public override async Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CartsAndOrdersProperties properties, CancellationToken cancellationToken)
    {
        if (recordsKey is not (Placed or Fulfilled))
        {
            throw new ArgumentException("The tile has no such bar.", nameof(recordsKey));
        }

        var found = await Orders(context, onlyFulfilled: recordsKey == Fulfilled)
            .OrderByDescending(nameof(OrderInfo.OrderCreatedWhen))
            .TopN(TableResult.MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        return new TableResult(
            [new("Order date", ReportFormat.Text), new("Number", ReportFormat.Text), new("Total", ReportFormat.Currency("USD"))],
            [.. found.Select(order => new object?[]
            {
                order.OrderCreatedWhen, order.OrderNumber, order.OrderGrandTotal,
            })]);
    }

    /// <summary>Builds the query of the orders placed in the range.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="onlyFulfilled">Whether to keep only the fulfilled ones.</param>
    /// <returns>The query, not yet run.</returns>
    private ObjectQuery<OrderInfo> Orders(ReportContext context, bool onlyFulfilled)
    {
        var placed = orders.Get()
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return onlyFulfilled
            ? placed.WhereIn(nameof(OrderInfo.OrderOrderStatusID), statuses.Get()
                .WhereEquals(nameof(OrderStatusInfo.OrderStatusName), "Fulfilled")
                .Column(nameof(OrderStatusInfo.OrderStatusID)))
            : placed;
    }
}
// docs:end carts-and-orders-widget

// docs:start carts-and-orders-by-month-widget
/// <summary>Two measures side by side in each month: the carts changed and the orders placed.</summary>
/// <param name="carts">Reads shopping carts.</param>
/// <param name="orders">Reads orders.</param>
public sealed class CartsAndOrdersByMonthWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders) : ReportWidget
{
    /// <summary>Counts carts and orders in each month of the selected range. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>A group of two columns per month, or a message when there is nothing to show or the range has too many months.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        // The first day of every month of the range.
        var first = new DateOnly(context.From.Year, context.From.Month, 1);
        int count = ((context.To.Year - first.Year) * 12) + context.To.Month - first.Month + 1;
        if (count > GroupedResult.MaxCategories)
        {
            return ReportResult.Empty($"Pick a range of up to {GroupedResult.MaxCategories} months.");
        }

        DateOnly[] months = [.. Enumerable.Range(0, count).Select(first.AddMonths)];
        var cartsChanged = await CountByMonth(carts, nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), context, cancellationToken);
        var ordersPlaced = await CountByMonth(orders, nameof(OrderInfo.OrderCreatedWhen), context, cancellationToken);
        if (cartsChanged.Count + ordersPlaced.Count == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new GroupedResult(
            [.. months.Select(month => new ReportCategory($"{month:yyyy-MM}") { Day = month })],
            [
                // One value per month, in the order of the months.
                new("Carts changed", [.. months.Select(month => (decimal?)cartsChanged.GetValueOrDefault(month))]),
                new("Orders placed", [.. months.Select(month => (decimal?)ordersPlaced.GetValueOrDefault(month))]),
            ],
            ReportFormat.Number,
            ReportArrangement.Clustered,
            BreakdownDisplay.Column)
        {
            Grain = ReportGrain.Month,
        };
    }

    /// <summary>Counts the objects of each month of the range. Reads the database.</summary>
    /// <typeparam name="TInfo">The object type.</typeparam>
    /// <param name="objects">Reads the objects.</param>
    /// <param name="dateColumn">The column with the time that places an object in a month.</param>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The count by the first day of the month; months without objects are missing.</returns>
    private static async Task<Dictionary<DateOnly, int>> CountByMonth<TInfo>(IInfoProvider<TInfo> objects, string dateColumn, ReportContext context, CancellationToken cancellationToken)
        where TInfo : AbstractInfoBase<TInfo>, IInfo, new()
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var found = await objects.Get()
            .Column(dateColumn)
            .WhereGreaterOrEquals(dateColumn, context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(dateColumn, context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        return found.Select(item => (DateTime)item.GetValue(dateColumn))
            .GroupBy(time => new DateOnly(time.Year, time.Month, 1))
            .ToDictionary(month => month.Key, month => month.Count());
    }
}
// docs:end carts-and-orders-by-month-widget

// docs:start monthly-target-widget
/// <summary>A newsletter service of your own.</summary>
public interface INewsletterClient
{
    /// <summary>Counts the sign-ups between two days, both included.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The number of sign-ups.</returns>
    public Task<int> CountSignUps(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}

/// <summary>The newsletter sign-ups of the range, measured against a target per month.</summary>
/// <param name="newsletter">Counts the sign-ups.</param>
public sealed class SignUpTargetWidget(INewsletterClient newsletter) : ReportWidget
{
    /// <summary>The sign-ups wanted in a month.</summary>
    private const decimal TargetPerMonth = 3000;

    /// <summary>Counts the sign-ups in the range. Calls the newsletter service.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The count, compared with the range's share of the monthly target.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        int signUps = await newsletter.CountSignUps(context.From, context.To, cancellationToken);
        return new KpiResult(signUps, context.ShareOfMonthly(TargetPerMonth), ReportFormat.Number)
        {
            Comparison = ReportComparison.Target,
        };
    }
}
// docs:end monthly-target-widget

// docs:start revenue-note-widget
/// <summary>Says how the revenue figures on a dashboard are counted.</summary>
public sealed class RevenueNoteWidget : ReportWidget
{
    /// <summary>Gives the note.</summary>
    /// <param name="context">Not used: the note is the same for every range and filter.</param>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>The note, on two lines.</returns>
    public override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new TextResult(
            "Revenue is what orders add up to, with tax and shipping.\nOrders of every status count."));
}
// docs:end revenue-note-widget
