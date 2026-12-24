#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalCommerce.UIPages;

using XperienceCommunity.Reporting;

// docs:start new-customers-registration
[assembly: RegisterReportDataSource<NewCustomersSource>(
    "DancingGoat.NewCustomers",
    "New customers",
    Description = "This data source reports store customers by the day they were created, with or without a member account.",
    IconName = Icons.UserCheckbox)]
// docs:end new-customers-registration

namespace DancingGoat.Reporting.Docs;

// docs:start new-customers-source
/// <summary>New store customers, read through Kentico's object API; the library groups and counts them as each tile's view asks.</summary>
/// <param name="customers">Reads store customers from the database.</param>
[RecordsPermission(CustomersApplication.IDENTIFIER)]
public sealed class NewCustomersSource(IInfoProvider<CustomerInfo> customers) : RowReportDataSource<CustomerInfo>
{
    /// <summary>
    /// Offers the creation date, whether the customer has a member account, and a count of customers. The names and email addresses show only as the
    /// records behind a number, to people who can view Kentico's Customers application.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<CustomerInfo> source) => source
        .TimeDimension("Created", "Created", customer => customer.CustomerCreatedWhen)
        .Dimension("HasAccount", "Has an account", customer => customer.CustomerMemberID > 0, ReportDimensionType.Boolean)
        .Count("Customers", "New customers")
        .Column("CreatedOn", "Created", customer => customer.CustomerCreatedWhen)
        .Column("FirstName", "First name", customer => customer.CustomerFirstName)
        .Column("LastName", "Last name", customer => customer.CustomerLastName)
        .Column("Email", "Email", customer => customer.CustomerEmail)
        .RecordsOnly();

    /// <summary>Loads the customers created in the range. Reads the database.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The customers, with only the columns that <see cref="Describe"/> reads.</returns>
    public override Task<IEnumerable<CustomerInfo>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen), nameof(CustomerInfo.CustomerMemberID), nameof(CustomerInfo.CustomerFirstName),
                nameof(CustomerInfo.CustomerLastName), nameof(CustomerInfo.CustomerEmail))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .TopN(MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
}
// docs:end new-customers-source
