namespace Boilerplate.Api.Configuration;

/// <summary>
/// Describes the document and declares the <c>X-API-Key</c> scheme of the platform access package,
/// so Scalar offers a key field and every generated client sends the header.
/// </summary>
public sealed class ApiKeyOpenApiTransformer : IOpenApiDocumentTransformer
{
    /// <summary>The title of the published document.</summary>
    public const string DocumentTitle = "Boilerplate API";

    /// <inheritdoc/>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        document.Info ??= new OpenApiInfo();
        document.Info.Title = DocumentTitle;
        document.Info.Description =
            "Sample SIMON AI LABS product API. Every route under /v1 and the MCP endpoint /mcp need an "
            + "API key from the customer portal in the X-API-Key header.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
        document.Components.SecuritySchemes[PlatformAccessDefaults.SecuritySchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = PlatformAccessDefaults.ApiKeyHeader,
            Description = "API key from the SIMON AI LABS customer portal.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(PlatformAccessDefaults.SecuritySchemeName, document)] = [],
        });

        return Task.CompletedTask;
    }
}
