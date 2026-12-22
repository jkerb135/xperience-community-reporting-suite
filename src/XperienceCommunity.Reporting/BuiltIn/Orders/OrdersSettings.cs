using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of an Orders or Products sold tile.</summary>
public sealed class OrdersSettings : IReportSettings
{
    /// <summary>Gets or sets the code names of the order statuses to count, the same on every environment; empty for every status, paid or not.</summary>
    [GeneralSelectorComponent(typeof(OrderStatusOptions), Label = "Order statuses",
        ExplanationText = "Leave empty for all statuses, also of orders that were canceled or not paid.", Order = 1)]
    public IEnumerable<string> OrderStatuses { get; set; } = [];
}
