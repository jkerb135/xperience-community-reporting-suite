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

    /// <summary>The contacts with their country.</summary>
    private const string Contacts = "OM_Contact c LEFT JOIN CMS_Country co ON co.CountryID = c.ContactCountryID";

    /// <summary>Declares the creation date, the country and a count.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(Contacts)
        .TimeDimension("Created", "Created", $"c.{nameof(ContactInfo.ContactCreated)}")
        .Dimension("Country", "Country", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .Measure("NewContacts", "New contacts", $"COUNT(DISTINCT c.{nameof(ContactInfo.ContactID)})", ReportFormat.Number);

    /// <summary>Leaves out contacts without a profile while Customer Data Platform is on. A profile has no creation date of its own, so its contact's counts.</summary>
    /// <param name="settings">Not used: there are none.</param>
    /// <returns>The contacts of profiles, or null for all contacts.</returns>
    public override string? From(ContactsSettings settings) => customerDataPlatform.IsEnabled
        ? $"{Contacts} INNER JOIN {CustomerDataPlatformNames.ProfileReferenceTable} r ON r.{CustomerDataPlatformNames.ProfileReferenceContactIdColumn} = c.{nameof(ContactInfo.ContactID)}"
        : null;

    /// <summary>Keeps the contacts of the selected country.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">Not used: there are none.</param>
    public override void Where(WhereCondition where, ReportQuery query, ContactsSettings settings)
    {
        if (query.Context.Filters.TryGetValue(ReportingFilters.Country, out string? country))
        {
            where.WhereEquals($"c.{nameof(ContactInfo.ContactCountryID)}", int.Parse(country, CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>The settings of the Contacts data source, which has none.</summary>
public sealed class ContactsSettings : IReportSettings
{
}
