using CMS.Commerce;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalCommerce.UIPages;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ProductsSoldSource>(
    ProductsSoldSource.Identifier,
    "{$xperiencecommunity.reporting.sources.productssold.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.productssold.description$}",
    IconName = Icons.Box,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Ordered items by the day of their order, for the same orders as <see cref="OrdersSource"/>.</summary>
/// <param name="options">Gives the currency of the amounts.</param>
[RecordsPermission(OrdersApplication.IDENTIFIER)]
internal sealed class ProductsSoldSource(IOptions<ReportingOptions> options) : SqlReportDataSource<OrdersSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.ProductsSold";

    /// <summary>
    /// The latest name each SKU was ordered under, so that a renamed product stays one product. SKUs that share a name get the SKU added, or they
    /// would be counted as one.
    /// </summary>
    private const string Products = "(SELECT n.OrderItemSKU, CASE WHEN COUNT(*) OVER (PARTITION BY n.OrderItemName) = 1 THEN n.OrderItemName"
        + " ELSE ISNULL(n.OrderItemName + ' ', '') + '(' + n.OrderItemSKU + ')' END AS ProductLabel"
        + " FROM (SELECT OrderItemSKU, OrderItemName, ROW_NUMBER() OVER (PARTITION BY OrderItemSKU ORDER BY OrderItemID DESC) AS Position"
        + " FROM Commerce_OrderItem WHERE OrderItemSKU <> '') n WHERE n.Position = 1)";

    /// <summary>The column this source adds for the product.</summary>
    private const string ProductColumn = "XperienceReportingProduct";

    /// <summary>The column this source adds for the SKU, because two of the tables it reads have one of the same name.</summary>
    private const string SkuColumn = "XperienceReportingSku";

    /// <summary>The name of an ordered item's product; an item without an SKU has only the name it was ordered under.</summary>
    private const string ProductName = $"ISNULL(product.ProductLabel, i.{nameof(OrderItemInfo.OrderItemName)})";

    /// <summary>Declares the order date, what items can be grouped by, and units, sales and orders.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From($"{OrdersSource.Orders} INNER JOIN Commerce_OrderItem i ON i.OrderItemOrderID = o.OrderID"
            + $" LEFT JOIN {Products} product ON product.OrderItemSKU = i.OrderItemSKU"
            + $" CROSS APPLY (SELECT {ProductName} AS {ProductColumn}, i.{nameof(OrderItemInfo.OrderItemSKU)} AS {SkuColumn}) names")
        .Reads<OrderInfo>("o")
        .Reads<OrderStatusInfo>("s")
        .Reads<CountryInfo>("co")
        .Reads<OrderItemInfo>("i")
        .TimeDimension("Created", "{$xperiencecommunity.reporting.sources.productssold.orderdate$}", $"o.{nameof(OrderInfo.OrderCreatedWhen)}")
        .Dimension("Product", "{$xperiencecommunity.reporting.sources.productssold.product$}", ProductName)
        .Dimension("Sku", "{$xperiencecommunity.reporting.sources.productssold.sku$}", $"i.{nameof(OrderItemInfo.OrderItemSKU)}")
        .Dimension("Status", "{$xperiencecommunity.reporting.sources.productssold.status$}", $"s.{nameof(OrderStatusInfo.OrderStatusDisplayName)}")
        .OffersFilter<OrderStatusInfo>(ReportingFilters.OrderStatus, s => s.OrderStatusName, "{$xperiencecommunity.reporting.sources.orders.statusfilter$}")
        .Dimension("Country", "{$xperiencecommunity.reporting.sources.productssold.country$}", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .LinksTo(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .OnMap($"co.{nameof(CountryInfo.CountryTwoLetterCode)}")
        .FilterBy(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .Measure("Units", "{$xperiencecommunity.reporting.sources.productssold.units$}", $"SUM(i.{nameof(OrderItemInfo.OrderItemQuantity)})", ReportFormat.Number)
        .Measure("Sales", "{$xperiencecommunity.reporting.sources.productssold.sales$}", $"SUM(i.{nameof(OrderItemInfo.OrderItemTotalPrice)})", ReportFormat.SiteCurrency)
        .Measure("Orders", "{$xperiencecommunity.reporting.sources.productssold.orders$}", $"COUNT(DISTINCT o.{nameof(OrderInfo.OrderID)})", ReportFormat.Number, additive: false, zeroWhenEmpty: true)
        .RecordsOnly();

    /// <summary>Gives the columns of the records, for those who may list them.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(OrdersSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(OrderInfo.OrderCreatedWhen), "{$xperiencecommunity.reporting.sources.productssold.orderdate$}", ReportFormat.Text),
            new(nameof(OrderInfo.OrderNumber), "{$xperiencecommunity.reporting.sources.orders.ordernumber$}", ReportFormat.Text),
            new(ProductColumn, "{$xperiencecommunity.reporting.sources.productssold.product$}", ReportFormat.Text),
            new(SkuColumn, "{$xperiencecommunity.reporting.sources.productssold.sku$}", ReportFormat.Text),
            new(nameof(OrderItemInfo.OrderItemQuantity), "{$xperiencecommunity.reporting.sources.productssold.units$}", ReportFormat.Number),
            new(nameof(OrderItemInfo.OrderItemTotalPrice), "{$xperiencecommunity.reporting.sources.productssold.sales$}", ReportFormat.SiteCurrency.InCurrency(options.Value.CurrencyCode)),
            new(nameof(OrderStatusInfo.OrderStatusDisplayName), "{$xperiencecommunity.reporting.sources.productssold.status$}", ReportFormat.Text),
            new(nameof(CountryInfo.CountryDisplayName), "{$xperiencecommunity.reporting.sources.productssold.country$}", ReportFormat.Text),
        ]);

    /// <summary>Keeps the items of orders with the chosen statuses.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings) => OrdersSource.Narrow(where, settings);
}
