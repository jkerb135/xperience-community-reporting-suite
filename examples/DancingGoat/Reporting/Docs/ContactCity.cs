#nullable enable

using CMS.ContactManagement;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start contact-city-registration
[assembly: RegisterReportDataSourceExtender<ContactCityExtender>("DancingGoat.ContactCity", "XperienceReporting.Contacts")]
// docs:end contact-city-registration

namespace DancingGoat.Reporting.Docs;

// docs:start contact-city-extender
/// <summary>Adds the city to Contacts tiles, as a field that editors can add to a dashboard as a filter.</summary>
public sealed class ContactCityExtender : SqlReportDataSourceExtender
{
    /// <summary>Adds the field and offers it as the filter <c>DancingGoat.City</c>.</summary>
    /// <param name="source">The Contacts data source.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Dimension<ContactInfo>("DancingGoatCity", "City", contact => contact.ContactCity)
        .OffersFilter<ContactInfo>("DancingGoat.City", contact => contact.ContactCity, "Contact city");
}
// docs:end contact-city-extender
