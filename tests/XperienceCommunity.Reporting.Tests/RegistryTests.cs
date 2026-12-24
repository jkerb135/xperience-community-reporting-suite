using System.Reflection;
using System.Reflection.Emit;

using CMS;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Discovery of widget and filter registrations, and the startup failures of invalid ones.</summary>
public class RegistryTests
{
    /// <summary>Builds an in-memory assembly carrying the given assembly attributes.</summary>
    private static Assembly Assembly(bool discoverable, params CustomAttributeBuilder[] registrations)
    {
        var attributes = registrations.ToList();
        if (discoverable)
        {
            attributes.Add(new CustomAttributeBuilder(typeof(AssemblyDiscoverableAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        return AssemblyBuilder.DefineDynamicAssembly(new AssemblyName($"Dynamic{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run, attributes);
    }

    /// <summary>Builds a widget registration with optional named arguments.</summary>
    private static CustomAttributeBuilder Widget<TWidget>(string identifier, params (string Property, object Value)[] named)
        where TWidget : ReportWidget
    {
        var type = typeof(RegisterReportWidgetAttribute<TWidget>);
        return new CustomAttributeBuilder(
            type.GetConstructor([typeof(string), typeof(string)])!,
            [identifier, "Name"],
            named.Select(argument => type.GetProperty(argument.Property)!).ToArray(),
            named.Select(argument => argument.Value).ToArray());
    }

    /// <summary>Builds a data source registration, reading the given filters.</summary>
    private static CustomAttributeBuilder Source<TSource>(string identifier, params string[] filters)
        where TSource : ReportDataSource
    {
        var type = typeof(RegisterReportDataSourceAttribute<TSource>);
        return filters.Length == 0
            ? new(type.GetConstructor([typeof(string), typeof(string)])!, [identifier, "Name"])
            : new(type.GetConstructor([typeof(string), typeof(string)])!, [identifier, "Name"], [type.GetProperty("Filters")!], [filters]);
    }

    /// <summary>Builds a filter registration.</summary>
    private static CustomAttributeBuilder Filter<TFilter>(string identifier)
        where TFilter : ReportFilter =>
        new(typeof(RegisterReportFilterAttribute<TFilter>).GetConstructor([typeof(string), typeof(string)])!, [identifier, "Name"]);

    /// <summary>Builds a system dashboard registration.</summary>
    private static CustomAttributeBuilder Dashboard(string codeName) =>
        new(typeof(RegisterSystemDashboardAttribute<ProbeSystemDashboard>).GetConstructor([typeof(string)])!, [codeName]);

    [Fact]
    public void AddXperienceReporting_discovers_the_registrations_of_discoverable_assemblies()
    {
        using var provider = new ServiceCollection().AddXperienceReporting().AddSingleton<WidgetProbe>().AddSingleton<SourceProbe>().BuildServiceProvider();
        var registry = provider.GetRequiredService<ReportRegistry>();

        var widget = registry.FindComponent("tests.probe");
        Assert.NotNull(widget);
        Assert.Equal(typeof(ProbeProperties), widget.SettingsType);
        Assert.Equal(["Tests.Channel"], widget.Filters.Select(filter => filter.Identifier));
        Assert.Contains(registry.Filters, filter => filter.Identifier == "Tests.Region");

        using var scope = provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ProbeWidget>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Registrations_count_only_in_assemblies_marked_discoverable(bool discoverable)
    {
        var registry = new ReportRegistry([Assembly(discoverable, Filter<ChannelFilter>("Dynamic.Channel"), Widget<ProbeWidget>("Dynamic.Probe"))]);

        Assert.Equal(discoverable, registry.FindComponent("Dynamic.Probe") is not null);
        Assert.Equal(discoverable, registry.Filters.Any(filter => filter.Identifier == "Dynamic.Channel"));
    }

    [Theory]
    [InlineData("duplicate widget", "acme.one")]
    [InlineData("duplicate filter", "ACME.FILTER")]
    [InlineData("invalid code name", "Acme One")]
    [InlineData("abstract widget", "Acme.Abstract")]
    [InlineData("abstract filter", "Acme.AbstractFilter")]
    [InlineData("unknown filter", "Acme.Missing")]
    [InlineData("minimum below 1", "Acme.One")]
    [InlineData("default below minimum", "Acme.One")]
    [InlineData("wider than the grid", "Acme.One")]
    [InlineData("taller than 24 rows", "Acme.One")]
    [InlineData("negative cache", "Acme.One")]
    [InlineData("typed column of an undeclared class", "Acme.One")]
    [InlineData("typed column that isn't a property", "Acme.One")]
    // Bug: a link to a filter the source never applies makes clicking a bar appear to do nothing.
    [InlineData("link to a filter the source doesn't read", "Acme.One")]
    // Bug: a tile follows a filter, and never says so when it ignores another.
    [InlineData("static widget with a filter", "Acme.One")]
    // Bug: a tile looks filtered and shows everything.
    [InlineData("filter nothing applies", "Acme.One")]
    [InlineData("FilterBy names a filter the registration doesn't", "Acme.One")]
    // Bugs: Show records is offered and always refused or empty, or lists the records of every group whichever bar was selected.
    [InlineData("records of a widget that loads none", "Acme.One")]
    [InlineData("records of a source without columns", "Acme.One")]
    [InlineData("records of a source that ignores the selection", "Acme.One")]
    [InlineData("records without an application or workspaces", "Acme.One")]
    [InlineData("records of an empty application", "Acme.One")]
    // Bugs: everyone who sees the dashboard can read single rows, or a source filters its records by workspaces nobody can be checked for and so hides them all.
    [InlineData("rows without a permission", "Acme.One")]
    [InlineData("rows in workspaces nobody names", "Acme.One")]
    [InlineData("rows in channels nobody names", "Acme.One")]
    // Bugs: two packages fight over one dashboard, or one with a code name that can't be stored is never created.
    [InlineData("duplicate system dashboard", "acme.one")]
    [InlineData("system dashboard with an invalid code name", "Acme One")]
    public void An_invalid_registration_fails_startup_naming_it(string problem, string named)
    {
        CustomAttributeBuilder[] registrations = problem switch
        {
            "duplicate widget" => [Widget<ProbeWidget>("Acme.One"), Widget<ProbeWidget>("acme.one")],
            "duplicate filter" => [Filter<ChannelFilter>("Acme.Filter"), Filter<RegionFilter>("ACME.FILTER")],
            "invalid code name" => [Widget<ProbeWidget>("Acme One")],
            "abstract widget" => [Widget<AbstractWidget>("Acme.Abstract")],
            "abstract filter" => [Filter<AbstractFilter>("Acme.AbstractFilter")],
            "unknown filter" => [Widget<ProbeWidget>("Acme.One", ("Filters", new[] { "Acme.Missing" }))],
            "minimum below 1" => [Widget<ProbeWidget>("Acme.One", ("MinWidth", 0))],
            "default below minimum" => [Widget<ProbeWidget>("Acme.One", ("MinHeight", 4), ("DefaultHeight", 3))],
            "wider than the grid" => [Widget<ProbeWidget>("Acme.One", ("DefaultWidth", 13))],
            "taller than 24 rows" => [Widget<ProbeWidget>("Acme.One", ("DefaultHeight", 25))],
            "static widget with a filter" => [Filter<ChannelFilter>("Tests.Channel"), Widget<ProbeWidget>("Acme.One", ("Filters", new[] { "Tests.Channel" }), ("IsStatic", true))],
            "negative cache" => [Widget<ProbeWidget>("Acme.One", ("CacheMinutes", -1))],
            "typed column of an undeclared class" => [Source<UndeclaredClassSource>("Acme.One")],
            "typed column that isn't a property" => [Source<NotAPropertySource>("Acme.One")],
            "link to a filter the source doesn't read" => [Filter<ChannelFilter>("Tests.Channel"), Source<ProbeSource>("Acme.One")],
            "filter nothing applies" => [Filter<ChannelFilter>("Tests.Channel"), Source<TypedCountrySource>("Acme.One", "Tests.Channel")],
            "FilterBy names a filter the registration doesn't" => [Filter<ChannelFilter>("Tests.Channel"), Source<ContactSource>("Acme.One")],
            "records of a widget that loads none" => [Widget<WidgetWithoutRecords>("Acme.One")],
            "records of a source without columns" => [Source<RecordsWithoutColumnsSource>("Acme.One")],
            "records of a source that ignores the selection" => [Source<SelectionIgnoredSource>("Acme.One")],
            "records without an application or workspaces" => [Source<NobodyNamedSource>("Acme.One")],
            "records of an empty application" => [Source<EmptyApplicationSource>("Acme.One")],
            "rows without a permission" => [Source<OpenRowsSource>("Acme.One")],
            "rows in workspaces nobody names" => [Source<UnnamedWorkspacesSource>("Acme.One")],
            "rows in channels nobody names" => [Source<UnnamedChannelsSource>("Acme.One")],
            "duplicate system dashboard" => [Dashboard("Acme.One"), Dashboard("acme.one")],
            "system dashboard with an invalid code name" => [Dashboard("Acme One")],
            _ => throw new ArgumentOutOfRangeException(nameof(problem)),
        };

        var exception = Assert.Throws<InvalidOperationException>(() => new ReportRegistry([Assembly(true, registrations)]));

        Assert.Contains(named, exception.Message, StringComparison.Ordinal);
    }

    // Bug: a site can't limit a filter of the library, or its limit works only when its assembly happens to be read last.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_derived_filter_replaces_the_one_it_derives_from_in_either_order(bool derivedFirst)
    {
        CustomAttributeBuilder[] registrations = [Filter<ChannelFilter>("Acme.Filter"), Filter<DerivedChannelFilter>("acme.filter")];

        var registry = new ReportRegistry([Assembly(true, derivedFirst ? [registrations[1], registrations[0]] : registrations)]);

        Assert.Equal(typeof(DerivedChannelFilter), Assert.Single(registry.Filters).FilterType);
    }

    [Fact]
    public void Startup_failure_lists_every_problem_at_once()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new ReportRegistry(
            [Assembly(true, Widget<ProbeWidget>("Acme One"), Widget<ProbeWidget>("Acme.Two", ("Filters", new[] { "Acme.Missing" })), Source<NoMeasureSource>("Acme.Three"))]));

        Assert.Contains("Acme One", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Acme.Missing", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Acme.Three", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(TwoTimeDimensionsSource))]
    [InlineData(typeof(NoMeasureSource))]
    [InlineData(typeof(DuplicateFieldSource))]
    [InlineData(typeof(TextMeasureSource))]
    [InlineData(typeof(SqlWithoutFromSource))]
    [InlineData(typeof(ThrowingSource))]
    public void An_invalid_data_source_description_fails_startup_naming_the_source(Type source)
    {
        var registration = (CustomAttributeBuilder)typeof(RegistryTests).GetMethod(nameof(Source), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(source).Invoke(null, ["Acme.Source", Array.Empty<string>()])!;

        var exception = Assert.Throws<InvalidOperationException>(() => new ReportRegistry([Assembly(true, registration)]));

        Assert.Contains("Acme.Source", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_valid_data_source_is_described_once_at_startup()
    {
        var registry = new ReportRegistry([Assembly(true, Filter<ChannelFilter>("Tests.Channel"), Source<ProbeSource>("Acme.Source", "Tests.Channel"))]);

        var source = registry.FindComponent("Acme.Source");
        Assert.NotNull(source);
        Assert.Equal(["Day", "Country", "Channel", "Count", "Unique", "Amount"], source.Schema!.Fields.Select(field => field.Identifier));
    }
}

/// <summary>Declares two time dimensions.</summary>
public sealed class TwoTimeDimensionsSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) =>
        source.TimeDimension("Created", "Created").TimeDimension("Modified", "Modified").Measure("Count", "Count", ReportFormat.Number);
}

/// <summary>Declares no measure.</summary>
public sealed class NoMeasureSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => source.Dimension("Country", "Country");
}

/// <summary>Declares one identifier twice, in different case.</summary>
public sealed class DuplicateFieldSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) =>
        source.Dimension("Country", "Country").Measure("country", "Countries", ReportFormat.Number);
}

/// <summary>Declares a measure formatted as text.</summary>
public sealed class TextMeasureSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => source.Measure("Count", "Count", ReportFormat.Text);
}

/// <summary>Declares SQL fields without a table.</summary>
public sealed class SqlWithoutFromSource : SqlReportDataSource<NoSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Measure("Count", "Count", "COUNT(*)", ReportFormat.Number);
}

/// <summary>Throws while describing itself.</summary>
public sealed class ThrowingSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => throw new InvalidOperationException("broken description");
}

/// <summary>A data source that is never queried, for description tests.</summary>
public abstract class InvalidSource : ReportDataSource
{
    /// <inheritdoc />
    public override Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken) => throw new NotSupportedException();
}

/// <summary>Settings with no fields.</summary>
public sealed class NoSettings : IReportSettings
{
}

/// <summary>Reads a column of a class it never declared.</summary>
public sealed class UndeclaredClassSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<CMS.ContactManagement.ContactInfo>("c")
        .Dimension<CMS.Globalization.CountryInfo>("Country", "Country", co => co.CountryDisplayName)
        .Count("Contacts", "Contacts");
}

/// <summary>Declares a typed column that is an expression, not a property.</summary>
public sealed class NotAPropertySource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<CMS.ContactManagement.ContactInfo>("c")
        .Dimension<CMS.ContactManagement.ContactInfo>("Name", "Name", c => c.ContactFirstName + c.ContactLastName)
        .Count("Contacts", "Contacts");
}

/// <summary>Names a permission for records it can't load.</summary>
[RecordsPermission("Tests.Application")]
public sealed class WidgetWithoutRecords : ReportWidget
{
    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) => throw new NotSupportedException();
}

/// <summary>Names a permission for records, but describes no columns.</summary>
[RecordsPermission("Tests.Application")]
public sealed class RecordsWithoutColumnsSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => source.Measure("Count", "Count", ReportFormat.Number).AppliesSelection();
}

/// <summary>Answers queries itself and doesn't say it applies the selection.</summary>
[RecordsPermission("Tests.Application")]
public sealed class SelectionIgnoredSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => source.Measure("Count", "Count", ReportFormat.Number).Dimension("Name", "Name").RecordsOnly();
}

/// <summary>Offers the Rows view and names no permission.</summary>
public sealed class OpenRowsSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) => source.Measure("Count", "Count", ReportFormat.Number).Rows();
}

/// <summary>Says which workspace a row belongs to, but not which workspaces it reads.</summary>
[RecordsPermission("Tests.Application")]
public sealed class UnnamedWorkspacesSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.From("T t").Measure("Count", "Count", "COUNT(*)", ReportFormat.Number)
        .InWorkspace(typeof(Kentico.Xperience.Admin.DigitalMarketing.UIPages.FormsApplication), "t.W").Rows();
}

/// <summary>Says which channel a row belongs to, but neither which channels it reads nor a channel application.</summary>
[RecordsPermission("Tests.Application")]
public sealed class UnnamedChannelsSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.From("T t").Measure("Count", "Count", "COUNT(*)", ReportFormat.Number)
        .InChannel("t.C").Rows();
}

/// <summary>Names neither an application nor workspaces.</summary>
[RecordsPermission]
public sealed class NobodyNamedSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) =>
        source.Measure("Count", "Count", ReportFormat.Number).Dimension("Name", "Name").RecordsOnly().AppliesSelection();
}

/// <summary>Names an empty application.</summary>
[RecordsPermission("")]
public sealed class EmptyApplicationSource : InvalidSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source) =>
        source.Measure("Count", "Count", ReportFormat.Number).Dimension("Name", "Name").RecordsOnly().AppliesSelection();
}
