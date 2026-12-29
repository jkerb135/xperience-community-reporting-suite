using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ContactsSource>(
    ContactsSource.Identifier,
    "{$xperiencecommunity.reporting.sources.contacts.displayname$}",
    CustomerDataPlatformDisplayName = "{$xperiencecommunity.reporting.sources.contacts.profilesdisplayname$}",
    Description = "{$xperiencecommunity.reporting.sources.contacts.description$}",
    IconName = Icons.Users,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country, ReportingFilters.State],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Contacts by the day they were created; with Customer Data Platform, only those that belong to a profile.</summary>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
[RecordsPermission(ContactManagementApplication.IDENTIFIER, Availability = ReportAvailability.WithoutCustomerDataPlatform)]
[RecordsPermission(CustomerDataPlatformNames.ProfilesApplication, Availability = ReportAvailability.WithCustomerDataPlatform)]
internal sealed class ContactsSource(CustomerDataPlatformDetector customerDataPlatform) : SqlReportDataSource<ContactsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Contacts";

    /// <summary>The contacts with their country and state.</summary>
    private const string Contacts = "OM_Contact c"
        + $" LEFT JOIN CMS_Country co ON co.CountryID = c.{nameof(ContactInfo.ContactCountryID)}"
        + $" LEFT JOIN CMS_State st ON st.StateID = c.{nameof(ContactInfo.ContactStateID)}";

    /// <summary>Declares the creation date, the country, the state, the status and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(Contacts + ContactStatus.ByEmail)
        .Reads<ContactInfo>("c")
        .Reads<CountryInfo>("co")
        .Reads<StateInfo>("st")
        .TimeDimension<ContactInfo>("Created", "{$xperiencecommunity.reporting.sources.contacts.created$}", c => c.ContactCreated)
        .Dimension<CountryInfo>("Country", "{$xperiencecommunity.reporting.sources.contacts.country$}", co => co.CountryDisplayName)
        .LinksTo<CountryInfo>(ReportingFilters.Country, co => co.CountryName)
        .OnMap<CountryInfo>(co => co.CountryTwoLetterCode)
        .FilterBy<CountryInfo>(ReportingFilters.Country, co => co.CountryName)
        .Dimension<StateInfo>("State", "{$xperiencecommunity.reporting.sources.contacts.state$}", st => st.StateDisplayName)
        .LinksTo<StateInfo>(ReportingFilters.State, st => st.StateName)
        .FilterBy<StateInfo>(ReportingFilters.State, st => st.StateName)
        .Dimension("Status", "{$xperiencecommunity.reporting.contactstatus$}", ContactStatus.Column, labels: ContactStatus.NameOf)
        .OffersFilter(ReportingFilters.ContactStatus, ContactStatus.Column)
        .CountDistinct<ContactInfo>("NewContacts", "{$xperiencecommunity.reporting.sources.contacts.newcontacts$}", c => c.ContactID)
        .RecordsOnly();

    /// <summary>Gives the columns of a person, for those who may list them.</summary>
    /// <param name="settings">Not used: there are none.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(ContactsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(ContactInfo.ContactCreated), "{$xperiencecommunity.reporting.sources.contacts.created$}", ReportFormat.Text),
            new(nameof(ContactInfo.ContactFirstName), "{$xperiencecommunity.reporting.sources.contacts.firstname$}", ReportFormat.Text),
            new(nameof(ContactInfo.ContactLastName), "{$xperiencecommunity.reporting.sources.contacts.lastname$}", ReportFormat.Text),
            new(nameof(ContactInfo.ContactEmail), "{$xperiencecommunity.reporting.sources.contacts.email$}", ReportFormat.Text),
            new(nameof(CountryInfo.CountryDisplayName), "{$xperiencecommunity.reporting.sources.contacts.country$}", ReportFormat.Text),
            new(nameof(StateInfo.StateDisplayName), "{$xperiencecommunity.reporting.sources.contacts.state$}", ReportFormat.Text),
        ]);

    /// <summary>Reads the status from the profile instead of the email address while Customer Data Platform is on.</summary>
    /// <param name="settings">Not used: there are none.</param>
    /// <returns>The contacts with their profile's status, or null for the contacts with their own.</returns>
    public override string? From(ContactsSettings settings) => customerDataPlatform.IsEnabled ? Contacts + ContactStatus.ByProfile : null;

    /// <summary>
    /// While Customer Data Platform is on, keeps only contacts with a profile. A profile has no creation date of its own, so its contact's
    /// counts.
    /// </summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">Not used: there are none.</param>
    public override void Where(WhereCondition where, ReportQuery query, ContactsSettings settings)
    {
        if (customerDataPlatform.IsEnabled)
        {
            where.WhereIn($"c.{nameof(ContactInfo.ContactID)}", new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }
                .From(CustomerDataPlatformNames.ProfileReferenceTable)
                .Column(CustomerDataPlatformNames.ProfileReferenceContactIdColumn));
        }
    }
}
