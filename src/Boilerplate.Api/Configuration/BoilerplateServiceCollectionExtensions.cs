namespace Boilerplate.Api.Configuration;

/// <summary>Registers everything the API needs. The one place to add a service.</summary>
public static class BoilerplateServiceCollectionExtensions
{
    /// <summary>Registers controllers, the sample slice, OpenAPI, MCP, health checks and API keys.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddBoilerplate(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddControllers();
        services.AddProblemDetails();
        services.AddHealthChecks();
        services.AddHttpContextAccessor();

        // Slices: one line per service interface.
        services.AddSingleton<IVatService, VatService>();
        services.AddSingleton<IAccessService, AccessService>();

        services.AddOpenApi(static options => options.AddDocumentTransformer<ApiKeyOpenApiTransformer>());

        // Stateless: every tool call is one POST and no instance holds a session another needs,
        // so the API scales horizontally on Cloud Run without sticky sessions.
        services.AddMcpServer()
            .WithHttpTransport(static options => options.Stateless = true)
            .WithTools([typeof(BoilerplateMcpTools)])
            .WithRequestFilters(static filters => filters
                .AddListToolsFilter(McpPlatformAccessFilter.ListTools)
                .AddCallToolFilter(McpToolErrorFilter.Create)
                .AddCallToolFilter(McpPlatformAccessFilter.CallTool));

        // SimonAiLabs.Platform.Access: X-API-Key checked against platform-service-api, per-tenant
        // limits, grants and central usage metering. This product decides only what is billed
        // (BoilerplateUsageClassifier); registered first, so the package keeps it.
        services.AddSingleton<IPlatformUsageClassifier, BoilerplateUsageClassifier>();
        services.AddPlatformAccess(configuration);

        return services;
    }
}
