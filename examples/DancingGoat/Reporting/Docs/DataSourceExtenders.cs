#nullable enable

using CMS.Commerce;
using CMS.ContactManagement;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

// docs:start returning-customers-registration
[assembly: RegisterReportDataSourceExtender<ReturningCustomersExtender>("DancingGoat.ReturningCustomers", "XperienceReporting.Orders")]
// docs:end returning-customers-registration

// docs:start contact-details-registration
[assembly: RegisterReportDataSourceExtender<ContactDetailsExtender>("DancingGoat.ContactDetails", "XperienceReporting.Contacts")]
// docs:end contact-details-registration

namespace DancingGoat.Reporting.Docs;

// docs:start returning-customers-extender
/// <summary>Lets Orders tiles tell a customer's first order from the later ones, and count only one of the two.</summary>
public sealed class ReturningCustomersExtender : SqlReportDataSourceExtender<ReturningCustomersSettings>
{
    /// <summary>Counts the customer's earlier orders beside each order, and adds a field and a measure from the count.</summary>
    /// <param name="source">The Orders data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Join("OUTER APPLY (SELECT COUNT(*) AS Orders FROM Commerce_Order previous"
            + $" WHERE previous.OrderCustomerID = {source.Columns.Of<OrderInfo>(order => order.OrderCustomerID)}"
            + $" AND previous.OrderID < {source.Columns.Of<OrderInfo>(order => order.OrderID)}) dancingGoatEarlier")
        .Dimension("CustomerType", "New or returning", "CASE WHEN dancingGoatEarlier.Orders = 0 THEN 'First order' ELSE 'Returning customer' END")
        .Measure("RepeatOrders", "Repeat orders", "SUM(CASE WHEN dancingGoatEarlier.Orders > 0 THEN 1 ELSE 0 END)", ReportFormat.Number);

    /// <summary>Keeps the orders the tile asks for.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Not used.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings of this extender.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, ReturningCustomersSettings settings)
    {
        if (settings.CustomerType == ReturningCustomersSettings.First)
        {
            where.WhereEquals("dancingGoatEarlier.Orders", 0);
        }
        else if (settings.CustomerType == ReturningCustomersSettings.Returning)
        {
            where.WhereGreaterThan("dancingGoatEarlier.Orders", 0);
        }
    }
}
// docs:end returning-customers-extender

// docs:start returning-customers-settings
/// <summary>What <see cref="ReturningCustomersExtender"/> adds to the settings of an Orders tile.</summary>
public sealed class ReturningCustomersSettings : IReportSettings
{
    /// <summary>The value for first orders.</summary>
    public const string First = "first";

    /// <summary>The value for later orders.</summary>
    public const string Returning = "returning";

    /// <summary>Gets or sets which orders count; empty for all of them.</summary>
    [DropDownComponent(Label = "New or returning customers", Options = ";All orders\r\nfirst;First orders\r\nreturning;Orders of returning customers")]
    public string CustomerType { get; set; } = string.Empty;
}
// docs:end returning-customers-settings

// docs:start contact-details-extender
/// <summary>Adds the job title and the date of the last change to Contacts tiles, and leaves the company's own people out of all of them.</summary>
public sealed class ContactDetailsExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the job title, by the name of its column, and a date a tile can follow instead of the day the contact was created.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Dimension<ContactInfo>("JobTitle", "Job title", "ContactJobTitle")
        .AdditionalDate<ContactInfo>("Changed", "Last change", contact => contact.ContactLastModified);

    /// <summary>Keeps contacts without an email address, and those whose address isn't the company's.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="columns">Writes the columns of the contact.</param>
    /// <param name="query">Not used.</param>
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query)
    {
        string email = columns.Of<ContactInfo>(contact => contact.ContactEmail);
        where.WhereNull(email).Or().WhereNotEndsWith(email, "@dancinggoat.example");
    }
}
// docs:end contact-details-extender
