using CMS.Commerce;
using CMS.DataEngine;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Lists the order statuses for the Order statuses setting.</summary>
/// <param name="statuses">Reads order statuses.</param>
internal sealed class OrderStatusOptions(IInfoProvider<OrderStatusInfo> statuses) : CodeNameOptions<OrderStatusInfo>(statuses);
