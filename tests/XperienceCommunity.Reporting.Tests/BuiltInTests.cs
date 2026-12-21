using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The data sources and the dashboard that come with the library, without a database.</summary>
public class BuiltInTests
{
    // Bug: the first dashboard names a measure, view or size its data sources don't have, so a new installation starts without it.
    [Fact]
    public async Task The_first_dashboard_can_be_created_and_every_tile_needs_the_marketing_data_permission()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();

        var dashboard = FirstDashboard.Define(customerDataPlatform: false);
        var result = await scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(dashboard, CancellationToken.None);

        Assert.True(result.Created);
        var registry = scope.ServiceProvider.GetRequiredService<ReportRegistry>();
        Assert.All(dashboard.Tiles, tile => Assert.Equal(ReportingPermissions.MarketingData, registry.FindComponent(tile.ComponentIdentifier)!.Permission));
    }

    // Bug: a site counts contacts as profiles, or profiles as contacts, because a source ignores Customer Data Platform.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void People_are_read_through_their_profile_only_with_Customer_Data_Platform(bool isEnabled)
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness { CustomerDataPlatform = isEnabled };
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, string>(), isEnabled);
        ReportQuery Count(string measure) => new(context, ReportQueryKind.Aggregate, [], [measure], [], null, 10);

        var contacts = new ContactsSource(detector).BuildQuery(Count("NewContacts"), new ContactsSettings()).ToString(false);
        var activities = new ActivitiesSource(detector).BuildQuery(Count("Contacts"), new ActivitiesSettings()).ToString(false);

        Assert.Equal(isEnabled, contacts.Contains("OM_ProfileReference", StringComparison.Ordinal));
        Assert.Equal(isEnabled, activities.Contains("OM_ProfileReference", StringComparison.Ordinal));
    }
}
