using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ContactsSource>(
    ContactsSource.Identifier,
    "{$xperiencecommunity.reporting.sources.contacts.displayname$}",
    CustomerDataPlatformDisplayName = "{$xperiencecommunity.reporting.sources.contacts.profilesdisplayname$}",
    Description = "{$xperiencecommunity.reporting.sources.contacts.description$}",
    IconName = Icons.Users,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Contacts by the day they were created; with Customer Data Platform, only those that belong to a profile.</summary>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
internal sealed class ContactsSource(CustomerDataPlatformDetector customerDataPlatform) : SqlReportDataSource<ContactsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Contacts";

    /// <summary>Declares the creation date, the country and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<ContactInfo>("c")
        .LeftJoin<ContactInfo, CountryInfo>("co", c => c.ContactCountryID, co => co.CountryID)
        .TimeDimension<ContactInfo>("Created", "{$xperiencecommunity.reporting.sources.contacts.created$}", c => c.ContactCreated)
        .Dimension<CountryInfo>("Country", "{$xperiencecommunity.reporting.sources.contacts.country$}", co => co.CountryDisplayName)
        .LinksTo<ContactInfo>(ReportingFilters.Country, c => c.ContactCountryID)
        .OnMap<CountryInfo>(co => co.CountryTwoLetterCode)
        .FilterBy<ContactInfo>(ReportingFilters.Country, c => c.ContactCountryID)
        .CountDistinct<ContactInfo>("NewContacts", "{$xperiencecommunity.reporting.sources.contacts.newcontacts$}", c => c.ContactID);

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
