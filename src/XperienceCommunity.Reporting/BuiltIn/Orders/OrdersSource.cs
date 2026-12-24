using CMS.Commerce;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalCommerce.UIPages;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<OrdersSource>(
    OrdersSource.Identifier,
    "{$xperiencecommunity.reporting.sources.orders.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.orders.description$}",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country])]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Orders by the day they were placed. Xperience doesn't store which statuses mean "paid", so the tile's settings choose which ones count.</summary>
/// <param name="options">Gives the currency of the amounts.</param>
[RecordsPermission(OrdersApplication.IDENTIFIER)]
internal sealed class OrdersSource(IOptions<ReportingOptions> options) : SqlReportDataSource<OrdersSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Orders";

    /// <summary>
    /// The orders with their status and billing country, one row per order. An order without a status, address or country stays in, and only the
    /// first billing address counts, so that no order counts twice.
    /// </summary>
    internal const string Orders = "Commerce_Order o"
        + " LEFT JOIN Commerce_OrderStatus s ON s.OrderStatusID = o.OrderOrderStatusID"
        + " OUTER APPLY (SELECT TOP 1 a.OrderAddressCountryID FROM Commerce_OrderAddress a"
        + " WHERE a.OrderAddressOrderID = o.OrderID AND a.OrderAddressType = 'billing' ORDER BY a.OrderAddressID) billing"
        + " LEFT JOIN CMS_Country co ON co.CountryID = billing.OrderAddressCountryID";

    /// <summary>The column this source adds for the customer.</summary>
    private const string CustomerColumn = "XperienceReportingCustomer";

    /// <summary>The orders with their customer's name and email address, or whichever of them is known.</summary>
    private static readonly string ordersWithCustomer = Orders
        + " LEFT JOIN Commerce_Customer c ON c.CustomerID = o.OrderCustomerID"
        + $" CROSS APPLY (SELECT {PersonSql.Label("c.CustomerFirstName", "c.CustomerLastName", "c.CustomerEmail")} AS {CustomerColumn}) customer";

    /// <summary>Declares the order date, what orders can be grouped by, their counts and amounts, and detail rows.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(ordersWithCustomer)
        .Reads<OrderInfo>("o")
        .Reads<OrderStatusInfo>("s")
        .Reads<CountryInfo>("co")
        .Reads<CustomerInfo>("c")
        .TimeDimension("Created", "{$xperiencecommunity.reporting.sources.orders.orderdate$}", $"o.{nameof(OrderInfo.OrderCreatedWhen)}")
        .Dimension("Status", "{$xperiencecommunity.reporting.sources.orders.status$}", $"s.{nameof(OrderStatusInfo.OrderStatusDisplayName)}")
        .OffersFilter<OrderStatusInfo>(ReportingFilters.OrderStatus, s => s.OrderStatusName, "{$xperiencecommunity.reporting.sources.orders.statusfilter$}")
        .Dimension("PaymentMethod", "{$xperiencecommunity.reporting.sources.orders.paymentmethod$}", $"o.{nameof(OrderInfo.OrderPaymentMethodDisplayName)}")
        .OffersFilter<OrderInfo>(ReportingFilters.PaymentMethod, o => o.OrderPaymentMethodDisplayName)
        .Dimension("ShippingMethod", "{$xperiencecommunity.reporting.sources.orders.shippingmethod$}", $"o.{nameof(OrderInfo.OrderShippingMethodDisplayName)}")
        .OffersFilter<OrderInfo>(ReportingFilters.ShippingMethod, o => o.OrderShippingMethodDisplayName)
        .Dimension("Country", "{$xperiencecommunity.reporting.sources.orders.country$}", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .LinksTo(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .OnMap($"co.{nameof(CountryInfo.CountryTwoLetterCode)}")
        .Dimension("Customer", "{$xperiencecommunity.reporting.sources.orders.customer$}", $"customer.{CustomerColumn}")
        .FilterBy(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .Measure("Orders", "{$xperiencecommunity.reporting.sources.orders.orders$}", "COUNT(*)", ReportFormat.Number)
        .Measure("OrderValue", "{$xperiencecommunity.reporting.sources.orders.ordervalue$}", $"SUM(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.SiteCurrency)
        .Measure("AverageOrderValue", "{$xperiencecommunity.reporting.sources.orders.averageordervalue$}", $"AVG(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.SiteCurrency, additive: false)
        .Measure("Customers", "{$xperiencecommunity.reporting.sources.orders.customers$}", $"COUNT(DISTINCT o.{nameof(OrderInfo.OrderCustomerID)})", ReportFormat.Number, additive: false, zeroWhenEmpty: true)
        .Measure("Tax", "{$xperiencecommunity.reporting.sources.orders.tax$}", $"SUM(o.{nameof(OrderInfo.OrderTotalTax)})", ReportFormat.SiteCurrency)
        .Measure("Shipping", "{$xperiencecommunity.reporting.sources.orders.shipping$}", $"SUM(o.{nameof(OrderInfo.OrderTotalShipping)})", ReportFormat.SiteCurrency)
        .Rows();

    /// <summary>Gives the columns of an order in the Rows view.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(OrdersSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(OrderInfo.OrderCreatedWhen), "{$xperiencecommunity.reporting.sources.orders.orderdate$}", ReportFormat.Text),
            new(nameof(OrderInfo.OrderNumber), "{$xperiencecommunity.reporting.sources.orders.ordernumber$}", ReportFormat.Text),
            new(CustomerColumn, "{$xperiencecommunity.reporting.sources.orders.customer$}", ReportFormat.Text),
            new(nameof(OrderStatusInfo.OrderStatusDisplayName), "{$xperiencecommunity.reporting.sources.orders.status$}", ReportFormat.Text),
            new(nameof(CountryInfo.CountryDisplayName), "{$xperiencecommunity.reporting.sources.orders.country$}", ReportFormat.Text),
            new(nameof(OrderInfo.OrderGrandTotal), "{$xperiencecommunity.reporting.sources.orders.ordervalue$}", ReportFormat.SiteCurrency.InCurrency(options.Value.CurrencyCode)),
        ]);

    /// <summary>Keeps the orders with the chosen statuses.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings) => Narrow(where, settings);

    /// <summary>Keeps the orders of <see cref="Orders"/> with the chosen statuses.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="settings">The tile's settings.</param>
    internal static void Narrow(WhereCondition where, OrdersSettings settings)
    {
        if (settings.OrderStatuses?.ToList() is { Count: > 0 } statuses)
        {
            where.WhereIn($"s.{nameof(OrderStatusInfo.OrderStatusName)}", statuses);
        }
    }
}
