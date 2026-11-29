namespace Boilerplate.Api.Middleware;

/// <summary>
/// Decides which calls the platform bills and under which operation name. The only usage decision
/// a product makes itself; counting, the monthly period and the report belong to the package.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A REST call counts under the endpoint name (<c>[EndpointName]</c>, for example
/// <c>CalculateVat</c>). An endpoint without a name is not billed, so <c>GetAccess</c> is not.</item>
/// <item>On <c>/mcp</c> only a tool call that ran and succeeded counts, as <see cref="McpToolCallOperation"/>;
/// <c>initialize</c>, <c>tools/list</c> and refused or failed tool calls are free.
/// <see cref="McpPlatformAccessFilter"/> marks the successful call.</item>
/// <item>As in the package, only a 2xx outcome counts.</item>
/// </list>
/// </remarks>
public sealed class BoilerplateUsageClassifier : PlatformUsageClassifier
{
    /// <summary>The operation name of a billed MCP tool call.</summary>
    public const string McpToolCallOperation = "mcp-tool-call";

    /// <summary>The <see cref="HttpContext.Items"/> key that marks a tool call which ran successfully.</summary>
    public const string ToolCallSucceededItem = "Boilerplate.McpToolCallSucceeded";

    /// <summary>The endpoints that are not billed although they have a name.</summary>
    private static readonly string[] FreeEndpoints = ["GetAccess"];

    /// <inheritdoc/>
    public override ValueTask<string?> ClassifyAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (IsMcp(context))
        {
            return ValueTask.FromResult<string?>(McpToolCallOperation);
        }

        string? name = context.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
        return ValueTask.FromResult(name is null || FreeEndpoints.Contains(name, StringComparer.Ordinal) ? null : name);
    }

    /// <inheritdoc/>
    public override bool Succeeded(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (IsMcp(context) && context.Items[ToolCallSucceededItem] is not true)
        {
            return false;
        }

        return base.Succeeded(context);
    }

    private static bool IsMcp(HttpContext context) =>
        context.Request.Path.StartsWithSegments(BoilerplateApplicationExtensions.McpRoute, StringComparison.OrdinalIgnoreCase);
}
