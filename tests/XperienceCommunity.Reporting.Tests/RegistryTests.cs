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

    /// <summary>Builds a filter registration.</summary>
    private static CustomAttributeBuilder Filter<TFilter>(string identifier)
        where TFilter : ReportFilter =>
        new(typeof(RegisterReportFilterAttribute<TFilter>).GetConstructor([typeof(string), typeof(string)])!, [identifier, "Name"]);

    [Fact]
    public void AddXperienceReporting_discovers_the_registrations_of_discoverable_assemblies()
    {
        using var provider = new ServiceCollection().AddXperienceReporting().AddSingleton<WidgetProbe>().BuildServiceProvider();
        var registry = provider.GetRequiredService<ReportRegistry>();

        var widget = registry.FindWidget("tests.probe");
        Assert.NotNull(widget);
        Assert.Equal(typeof(ProbeProperties), widget.PropertiesType);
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

        Assert.Equal(discoverable, registry.FindWidget("Dynamic.Probe") is not null);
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
            "negative cache" => [Widget<ProbeWidget>("Acme.One", ("CacheMinutes", -1))],
            _ => throw new ArgumentOutOfRangeException(nameof(problem)),
        };

        var exception = Assert.Throws<InvalidOperationException>(() => new ReportRegistry([Assembly(true, registrations)]));

        Assert.Contains(named, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Startup_failure_lists_every_problem_at_once()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new ReportRegistry(
            [Assembly(true, Widget<ProbeWidget>("Acme One"), Widget<ProbeWidget>("Acme.Two", ("Filters", new[] { "Acme.Missing" })))]));

        Assert.Contains("Acme One", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Acme.Missing", exception.Message, StringComparison.Ordinal);
    }
}
