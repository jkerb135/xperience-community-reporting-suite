using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of an Orders or Products sold tile.</summary>
public sealed class OrdersSettings : IReportSettings
{
    /// <summary>Gets or sets the code names of the order statuses to count, the same on every environment; empty for every status, paid or not.</summary>
    [GeneralSelectorComponent(typeof(OrderStatusOptions), Label = "{$xperiencecommunity.reporting.sources.orders.settings.orderstatuses.label$}",
        ExplanationText = "{$xperiencecommunity.reporting.sources.orders.settings.orderstatuses.explanation$}", Order = 1)]
    public IEnumerable<string> OrderStatuses { get; set; } = [];
}
