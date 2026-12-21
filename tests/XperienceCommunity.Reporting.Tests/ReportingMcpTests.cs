using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Where the reporting MCP endpoint exists.</summary>
public class ReportingMcpTests
{
    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public async Task The_endpoint_is_mapped_only_in_Development(string environment, bool mapped)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });

        // The library also needs Kentico's services, which this host doesn't have; mapping an endpoint uses none of them.
        builder.Host.UseDefaultServiceProvider(options => options.ValidateOnBuild = false);
        builder.Services.AddXperienceReporting();
        builder.Services.AddXperienceReportingMcp(options => options.Secret = new string('s', 32));
        await using var app = builder.Build();

        app.MapXperienceReportingMcp("/reporting/mcp");

        Assert.Equal(mapped, ((IEndpointRouteBuilder)app).DataSources.Any(source => source.Endpoints.Count > 0));
    }
}
