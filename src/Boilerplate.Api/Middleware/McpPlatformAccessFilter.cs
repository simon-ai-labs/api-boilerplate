namespace Boilerplate.Api.Middleware;

/// <summary>
/// Applies the grants of the platform access package to MCP, where every tool shares the one
/// endpoint <c>/mcp</c> and the package's endpoint-based grant check therefore cannot see a tool.
/// </summary>
/// <remarks>
/// A tool class or method carries <see cref="RequirePlatformGrantAttribute"/> exactly like a
/// controller. <c>tools/list</c> shows a key only the tools it may call, and <c>tools/call</c> of
/// any other tool is refused with <see cref="PlatformAccessForbiddenException"/>, which
/// <see cref="McpToolErrorFilter"/> turns into a tool error. With keys off there is no access on the
/// request and everything is listed and callable, as in the package.
/// </remarks>
public static class McpPlatformAccessFilter
{
    /// <summary>Removes the tools the calling key holds no grant for from <c>tools/list</c>.</summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The wrapping handler.</returns>
    public static McpRequestHandler<ListToolsRequestParams, ListToolsResult> ListTools(
        McpRequestHandler<ListToolsRequestParams, ListToolsResult> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return async (context, cancellationToken) =>
        {
            ListToolsResult result = await next(context, cancellationToken).ConfigureAwait(false);
            if (AccessOf(context) is not PlatformAccess access || context.Server.ServerOptions.ToolCollection is not { } tools)
            {
                return result;
            }

            result.Tools = [.. result.Tools.Where(tool => !tools.TryGetPrimitive(tool.Name, out McpServerTool? server) || access.HasAnyGrant(GrantOf(server))).ToList()];
            return result;
        };
    }

    /// <summary>Refuses a tool call without the grant, and marks a successful one for billing.</summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The wrapping handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> CallTool(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return async (context, cancellationToken) =>
        {
            IPlatformGrantMetadata? grant = GrantOf(context.MatchedPrimitive);
            if (AccessOf(context) is PlatformAccess access && !access.HasAnyGrant(grant))
            {
                throw new PlatformAccessForbiddenException(grant!.AnyOf);
            }

            CallToolResult result = await next(context, cancellationToken).ConfigureAwait(false);
            if (result.IsError is not true && HttpOf(context) is HttpContext http)
            {
                http.Items[BoilerplateUsageClassifier.ToolCallSucceededItem] = true;
            }

            return result;
        };
    }

    private static IPlatformGrantMetadata? GrantOf(IMcpServerPrimitive? primitive) =>
        primitive?.Metadata.OfType<IPlatformGrantMetadata>().LastOrDefault();

    private static HttpContext? HttpOf(MessageContext context) =>
        context.Services?.GetService<IHttpContextAccessor>()?.HttpContext;

    private static PlatformAccess? AccessOf(MessageContext context) => HttpOf(context)?.GetPlatformAccess();
}
