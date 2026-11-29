namespace Boilerplate.Api.Configuration;

/// <summary>Builds the request pipeline. The order is part of the contract.</summary>
public static class BoilerplateApplicationExtensions
{
    /// <summary>The route of the Scalar API reference.</summary>
    public const string DocumentationRoute = "/docs";

    /// <summary>The route of the MCP endpoint.</summary>
    public const string McpRoute = "/mcp";

    /// <summary>Adds middleware and maps every endpoint.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The same application.</returns>
    public static WebApplication UseBoilerplate(this WebApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);

        // 1. The error boundary wraps everything, including the key check.
        application.UseMiddleware<GlobalExceptionMiddleware>();

        // 2. Routing, then the key check: the usage classifier may read endpoint metadata.
        application.UseRouting();
        application.UsePlatformAccess();

        // 3. Endpoints.
        application.MapControllers();
        application.MapMcp(McpRoute).ExcludeFromDescription();

        application.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = static _ => false });
        application.MapHealthChecks("/health/ready");

        application.MapOpenApi();
        application.MapScalarApiReference(DocumentationRoute, static options =>
        {
            options.WithTitle(ApiKeyOpenApiTransformer.DocumentTitle);
            options.DefaultFonts = false;
            options.Telemetry = false;
            options.AddServer("/");
            options.AddPreferredSecuritySchemes(PlatformAccessDefaults.SecuritySchemeName);
        });

        application.MapGet("/", static () => Results.Redirect(DocumentationRoute)).ExcludeFromDescription();

        return application;
    }
}
