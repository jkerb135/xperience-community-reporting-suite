#nullable enable

using System;

using CMS.Commerce;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

// docs:start overdue-orders-registration
[assembly: RegisterReportDataSourceExtender<OverdueOrdersExtender>("DancingGoat.OverdueOrders", "XperienceReporting.Orders")]
// docs:end overdue-orders-registration

namespace DancingGoat.Reporting.Docs;

// docs:start overdue-orders-extender
/// <summary>Lets an Orders tile count only orders placed longer ago than a number of days.</summary>
/// <param name="time">Tells which day it is on the server, whose time zone orders are stored in.</param>
public sealed class OverdueOrdersExtender(TimeProvider time) : SqlReportDataSourceExtender<OverdueOrdersSettings>
{
    /// <summary>Adds no fields: the setting only narrows the orders.</summary>
    /// <param name="source">Not used.</param>
    public override void Describe(SqlReportDataSourceBuilder source)
    {
    }

    /// <summary>Keeps the orders that are older than the tile's number of days; all of them when it has none.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Writes the columns of the order.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings of this extender.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, OverdueOrdersSettings settings)
    {
        if (settings.OlderThanDays is { } days)
        {
            // Whole days: with 14, an order placed at any time 14 days ago isn't overdue yet.
            where.WhereLessThan(columns.Of<OrderInfo>(order => order.OrderCreatedWhen), time.GetLocalNow().Date.AddDays(-days));
        }
    }
}
// docs:end overdue-orders-extender

// docs:start overdue-orders-settings
/// <summary>What <see cref="OverdueOrdersExtender"/> adds to the settings of an Orders tile.</summary>
public sealed class OverdueOrdersSettings : IReportSettings
{
    /// <summary>Gets or sets how many days old an order is at most without counting; null for orders of any age.</summary>
    [NumberInputComponent(Label = "Older than (days)", ExplanationText = "Leave empty for orders of any age.")]
    [MinimumIntegerValueValidationRule(0, ErrorMessage = "Enter a number from 0 to 3650.")]
    [MaximumIntegerValueValidationRule(3650, ErrorMessage = "Enter a number from 0 to 3650.")]
    public int? OlderThanDays { get; set; }
}
// docs:end overdue-orders-settings
