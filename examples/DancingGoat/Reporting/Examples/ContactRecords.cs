#nullable enable

using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.ContactManagement;
using CMS.DataEngine;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Examples;

/// <summary>Lists contacts as the records behind a widget's number.</summary>
public static class ContactRecords
{
    /// <summary>Lists the contacts of some activities, the newest contact first. Reads the database.</summary>
    /// <param name="contacts">Reads contacts.</param>
    /// <param name="contactIds">The query of the activities, returning only the contact IDs.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>At most one row more than a table shows, which tells people that there are others.</returns>
    public static async Task<TableResult> ToRecords(this IInfoProvider<ContactInfo> contacts, ObjectQuery<ActivityInfo> contactIds, CancellationToken cancellationToken)
    {
        var found = await contacts.Get()
            .WhereIn(nameof(ContactInfo.ContactID), contactIds)
            .OrderByDescending(nameof(ContactInfo.ContactCreated))
            .TopN(TableResult.MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        return new TableResult(
            [new("Created", ReportFormat.Text), new("First name", ReportFormat.Text), new("Last name", ReportFormat.Text), new("Email", ReportFormat.Text)],
            [.. found.Select(contact => new object?[]
            {
                contact.ContactCreated.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), contact.ContactFirstName, contact.ContactLastName, contact.ContactEmail,
            })]);
    }
}
