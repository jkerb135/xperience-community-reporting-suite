#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

// docs:start orders-settings
/// <summary>
/// The settings marketers set on an Orders tile. Kentico draws the form from these attributes, runs the validation rules when the dialog is
/// applied, and the tile stores the values as JSON.
/// </summary>
[FormCategory(Label = "Orders", Order = 0)]
public sealed class OrdersSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the order status to count; empty for every status.</summary>
    [DropDownComponent(Label = "Order status", DataProviderType = typeof(OrderStatusOptionsProvider), Placeholder = "All statuses", Order = 1)]
    public string? OrderStatus { get; set; }

    /// <summary>Gets or sets the IDs of the payment methods to count; empty for every method.</summary>
    [ObjectIdSelectorComponent(PaymentMethodInfo.OBJECT_TYPE, Label = "Payment methods", MaximumItems = 0, Order = 2)]
    public IEnumerable<int> PaymentMethods { get; set; } = [];

    /// <summary>Gets or sets whether to count only orders with a grand total of at least <see cref="MinimumTotal"/>.</summary>
    [CheckBoxComponent(Label = "Only large orders", Order = 3)]
    public bool OnlyLargeOrders { get; set; }

    /// <summary>Gets or sets the smallest grand total counted; asked for, and required, only while <see cref="OnlyLargeOrders"/> is checked.</summary>
    [NumberInputComponent(Label = "Minimum grand total", Order = 4)]
    [VisibleIfTrue(nameof(OnlyLargeOrders))]
    [RequiredValidationRule(ErrorMessage = "Enter the smallest grand total to count.")]
    [MinimumIntegerValueValidationRule(1, ErrorMessage = "Enter a grand total of 1 or more.")]
    public int? MinimumTotal { get; set; }
}

/// <summary>Lists the store's order statuses for the Order status drop-down, in the order the store uses them.</summary>
/// <param name="statuses">Reads order statuses.</param>
public sealed class OrderStatusOptionsProvider(IInfoProvider<OrderStatusInfo> statuses) : IDropDownOptionsProvider
{
    /// <summary>Gives one option per order status. Reads the database.</summary>
    /// <returns>The options; the value is the status's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await statuses.Get().OrderBy(nameof(OrderStatusInfo.OrderStatusOrder)).GetEnumerableTypedResultAsync())
            .Select(status => new DropDownOptionItem { Value = status.OrderStatusName, Text = status.OrderStatusDisplayName });
}
// docs:end orders-settings
