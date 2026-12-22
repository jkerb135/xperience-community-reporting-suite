#nullable enable

using CMS.Commerce;
using CMS.ContactManagement;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start returning-customers-registration
[assembly: RegisterReportDataSourceExtender<ReturningCustomersExtender>("DancingGoat.ReturningCustomers", "XperienceReporting.Orders")]
// docs:end returning-customers-registration

// docs:start contact-details-registration
[assembly: RegisterReportDataSourceExtender<ContactDetailsExtender>("DancingGoat.ContactDetails", "XperienceReporting.Contacts")]
// docs:end contact-details-registration

namespace DancingGoat.Reporting.Docs;

// docs:start returning-customers-extender
/// <summary>Lets Orders tiles tell a customer's first order from the later ones.</summary>
public sealed class ReturningCustomersExtender : SqlReportDataSourceExtender
{
    /// <summary>Counts the customer's earlier orders beside each order, and adds a field and a measure from the count.</summary>
    /// <param name="source">The Orders data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Join("OUTER APPLY (SELECT COUNT(*) AS Orders FROM Commerce_Order previous"
            + $" WHERE previous.OrderCustomerID = {source.Columns.Of<OrderInfo>(order => order.OrderCustomerID)}"
            + $" AND previous.OrderID < {source.Columns.Of<OrderInfo>(order => order.OrderID)}) dancingGoatEarlier")
        .Dimension("CustomerType", "New or returning", "CASE WHEN dancingGoatEarlier.Orders = 0 THEN 'First order' ELSE 'Returning customer' END")
        .Measure("RepeatOrders", "Repeat orders", "SUM(CASE WHEN dancingGoatEarlier.Orders > 0 THEN 1 ELSE 0 END)", ReportFormat.Number);
}
// docs:end returning-customers-extender

// docs:start contact-details-extender
/// <summary>Adds the job title to Contacts tiles, and leaves the company's own people out of all of them.</summary>
public sealed class ContactDetailsExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the job title, by the name of its column.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Dimension<ContactInfo>("JobTitle", "Job title", "ContactJobTitle");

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
