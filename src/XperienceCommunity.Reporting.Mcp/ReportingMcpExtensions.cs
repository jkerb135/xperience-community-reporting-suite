using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;

using XperienceCommunity.Reporting.Mcp;
using XperienceCommunity.Reporting.Registration;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers and maps the reporting MCP server, with which a coding agent builds and checks dashboards on a developer's own site.</summary>
public static partial class ReportingMcpExtensions
{
    /// <summary>
    /// Adds the reporting MCP server. Its tools are served only at the endpoint <see cref="MapXperienceReportingMcp"/> maps, not at the
    /// application's other MCP endpoints. Requires <c>AddXperienceReporting</c>. In the Development environment the host doesn't start
    /// without a secret of at least <see cref="ReportingMcpOptions.MinSecretLength"/> characters.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Sets the options, the secret among them.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="ArgumentNullException">When an argument is null.</exception>
    /// <exception cref="InvalidOperationException">When this method was already called.</exception>
    public static IServiceCollection AddXperienceReportingMcp(this IServiceCollection services, Action<ReportingMcpOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        if (services.Any(service => service.ServiceType == typeof(ToolServer)))
        {
            throw new InvalidOperationException("AddXperienceReportingMcp was called twice. Call it once.");
        }

        // Only Development needs the secret: elsewhere nothing is mapped, and a forgotten call mustn't stop the site from starting.
        services.AddOptions<ReportingMcpOptions>()
            .Configure(configure)
            .Validate<IHostEnvironment>((options, environment) => !environment.IsDevelopment() || options.Secret?.Length >= ReportingMcpOptions.MinSecretLength,
                $"The reporting MCP server needs a secret of at least {ReportingMcpOptions.MinSecretLength} characters. Set ReportingMcpOptions.Secret from configuration that is never committed.")
            .ValidateOnStart();
        services.AddSingleton<ToolServer>();
        services.AddScoped<ReportingTools>();
        services.AddMcpServer().WithHttpTransport();

        // Every MCP endpoint of the application shares one server registration, so the tools aren't registered with it; each request to this
        // library's endpoint gets them, and only them, here. Runs after the application's own session callback, which it keeps.
        services.PostConfigure<HttpServerTransportOptions>(transport =>
        {
            var applicationCallback = transport.ConfigureSessionOptions;
            transport.ConfigureSessionOptions = async (context, server, cancellationToken) =>
            {
                if (applicationCallback is not null)
                {
                    await applicationCallback(context, server, cancellationToken);
                }

                if (context.GetEndpoint()?.Metadata.GetMetadata<ReportingEndpoint>() is not null)
                {
                    context.RequestServices.GetRequiredService<ToolServer>().Serve(server);
                }
            };
        });
        return services;
    }

    /// <summary>
    /// Maps the reporting MCP endpoint (Streamable HTTP, stateless) in the Development environment. It answers only requests that come from
    /// this machine, are addressed to localhost and send the secret as <c>Authorization: Bearer</c>; the tools check no user's permissions.
    /// In any other environment nothing is mapped and a warning is logged.
    /// </summary>
    /// <param name="endpoints">The application's endpoints.</param>
    /// <param name="pattern">The endpoint's route, such as <c>/reporting/mcp</c>.</param>
    /// <returns>The application's endpoints, for chaining.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="endpoints"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// In Development, when <see cref="AddXperienceReportingMcp"/> or <c>AddXperienceReporting</c> wasn't called, or the application's MCP HTTP
    /// transport isn't stateless.
    /// </exception>
    /// <exception cref="OptionsValidationException">In Development, when the secret is missing or too short.</exception>
    public static IEndpointRouteBuilder MapXperienceReportingMcp(this IEndpointRouteBuilder endpoints, [StringSyntax("Route")] string pattern)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var services = endpoints.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ReportingMcpExtensions).FullName!);
        if (!services.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            NotMapped(logger);
            return endpoints;
        }

        if (services.GetService<ToolServer>() is null || services.GetService<ReportRegistry>() is null)
        {
            throw new InvalidOperationException("Call AddXperienceReporting and AddXperienceReportingMcp before mapping the reporting MCP endpoint.");
        }

        // A session started here could be continued by its ID at another MCP endpoint of the application, past this one's guard.
        if (services.GetRequiredService<IOptions<HttpServerTransportOptions>>().Value.SessionMode != HttpServerSessionMode.Stateless)
        {
            throw new InvalidOperationException("The reporting MCP endpoint needs the stateless MCP HTTP transport (HttpServerTransportOptions.SessionMode = Stateless).");
        }

        var guard = new LocalRequestGuard(services.GetRequiredService<IOptions<ReportingMcpOptions>>().Value.Secret!);
        var endpoint = endpoints.MapMcp(pattern).WithMetadata(new ReportingEndpoint());

        // Added last, so the guard runs before the MCP handler and anything else wrapped around it.
        endpoint.Finally(builder =>
        {
            var next = builder.RequestDelegate!;
            builder.RequestDelegate = context =>
            {
                if (guard.FindProblem(context.Request) is not { } problem)
                {
                    return next(context);
                }

                Refused(logger, problem.Reason);
                context.Response.StatusCode = problem.StatusCode;
                return Task.CompletedTask;
            };
        });
        return endpoints;
    }

    /// <summary>Logs that the endpoint is off outside Development.</summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 31, EventName = "MCP_NOT_MAPPED", Level = LogLevel.Warning,
        Message = "The reporting MCP endpoint is for local development only and wasn't mapped, because this isn't the Development environment.")]
    private static partial void NotMapped(ILogger logger);

    /// <summary>Logs a refused request.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="reason">Why; holds nothing the request sent.</param>
    [LoggerMessage(EventId = 32, EventName = "MCP_REFUSED", Level = LogLevel.Warning, Message = "The reporting MCP endpoint refused a request because {Reason}.")]
    private static partial void Refused(ILogger logger, string reason);

    /// <summary>Marks the endpoint that serves the reporting tools.</summary>
    private sealed class ReportingEndpoint;

    /// <summary>The reporting tools as MCP tools, created once.</summary>
    private sealed class ToolServer
    {
        /// <summary>The tools; each call runs on a <see cref="ReportingTools"/> of the request's own scope.</summary>
        private readonly McpServerTool[] tools =
            [.. typeof(ReportingTools).GetMethods()
                .Where(method => method.IsDefined(typeof(McpServerToolAttribute)))
                .Select(method => McpServerTool.Create(method, request => request.Services!.GetRequiredService<ReportingTools>()))];

        /// <summary>The version of this package, which the server reports.</summary>
        private readonly string version = typeof(ToolServer).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

        /// <summary>
        /// Makes <paramref name="server"/> the reporting server: its tools and nothing else the application registered (its tools, prompts,
        /// resources and handlers).
        /// </summary>
        /// <param name="server">The options of the server that answers the current request; changed in place.</param>
        public void Serve(McpServerOptions server)
        {
            server.ServerInfo = new() { Name = "Xperience Reporting", Version = version };
            server.ServerInstructions = null;
            server.Capabilities = null;
            server.Handlers = new();
            server.PromptCollection = null;
            server.ResourceCollection = null;
            server.ToolCollection = [.. tools];
        }
    }
}
