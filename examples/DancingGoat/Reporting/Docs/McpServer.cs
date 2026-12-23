#nullable enable

// docs:start mcp-server-usings
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
// docs:end mcp-server-usings

namespace DancingGoat.Reporting.Docs;

// docs:start mcp-server
/// <summary>The MCP server a coding agent builds dashboards with, on a developer's own machine and only when a secret is configured.</summary>
public static class McpServer
{
    /// <summary>Adds the server. Call it next to <c>AddXperienceReporting</c>.</summary>
    /// <param name="builder">The application's builder.</param>
    public static void AddReportingMcp(this WebApplicationBuilder builder)
    {
        // Never put the secret in appsettings.json: use user secrets or the ReportingMcp__Secret environment variable.
        if (builder.Environment.IsDevelopment() && builder.Configuration["ReportingMcp:Secret"] is { Length: > 0 } secret)
        {
            builder.Services.AddXperienceReportingMcp(options => options.Secret = secret);
        }
    }

    /// <summary>Maps the server's endpoint. Call it where the application maps its other endpoints.</summary>
    /// <param name="app">The application.</param>
    public static void MapReportingMcp(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() && app.Configuration["ReportingMcp:Secret"] is { Length: > 0 })
        {
            app.MapXperienceReportingMcp("/reporting/mcp");
        }
    }
}
// docs:end mcp-server
