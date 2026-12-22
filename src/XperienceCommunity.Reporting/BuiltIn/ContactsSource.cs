using System.Globalization;

using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ContactsSource>(
    ContactsSource.Identifier,
    "Contacts",
    CustomerDataPlatformDisplayName = "Profiles",
    Description = "People your site got to know, by the day they were first seen and their country.",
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
        .TimeDimension<ContactInfo>("Created", "Created", c => c.ContactCreated)
        .Dimension<CountryInfo>("Country", "Country", co => co.CountryDisplayName)
        .LinksTo<ContactInfo>(ReportingFilters.Country, c => c.ContactCountryID)
        .OnMap<CountryInfo>(co => co.CountryTwoLetterCode)
        .CountDistinct<ContactInfo>("NewContacts", "New contacts", c => c.ContactID);

    /// <summary>
    /// Keeps the contacts of the selected country and, while Customer Data Platform is on, only contacts with a profile. A profile has no creation
    /// date of its own, so its contact's counts.
    /// </summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">Not used: there are none.</param>
    public override void Where(WhereCondition where, ReportQuery query, ContactsSettings settings)
    {
        if (query.Context.Filters.TryGetValue(ReportingFilters.Country, out string? country))
        {
            where.WhereEquals($"c.{nameof(ContactInfo.ContactCountryID)}", int.Parse(country, CultureInfo.InvariantCulture));
        }

        if (customerDataPlatform.IsEnabled)
        {
            where.WhereIn($"c.{nameof(ContactInfo.ContactID)}", new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }
                .From(CustomerDataPlatformNames.ProfileReferenceTable)
                .Column(CustomerDataPlatformNames.ProfileReferenceContactIdColumn));
        }
    }
}

/// <summary>The settings of the Contacts data source, which has none.</summary>
public sealed class ContactsSettings : IReportSettings
{
}
