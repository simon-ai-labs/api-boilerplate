namespace Boilerplate.Api.Middleware;

/// <summary>
/// What <see cref="GlobalExceptionMiddleware"/> is for REST, this filter is for MCP tool calls: a
/// <see cref="BoilerplateException"/> thrown by a tool becomes a tool result with
/// <c>isError: true</c> and the caller-safe message, instead of the SDK's generic error text.
/// </summary>
/// <remarks>
/// The <c>/mcp</c> request itself still answers <c>200</c>, so the filter also records the real
/// status for the platform access package: a failed tool call is not counted as usage. Anything
/// else is left to the SDK and the central middleware. Together with
/// <see cref="GlobalExceptionMiddleware"/> this is the only <c>catch</c> in the service.
/// </remarks>
public static class McpToolErrorFilter
{
    /// <summary>Wraps the next call-tool handler.</summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The wrapping handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Create(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return async (context, cancellationToken) =>
        {
            try
            {
                return await next(context, cancellationToken).ConfigureAwait(false);
            }
            catch (BoilerplateException exception)
            {
                if (context.Services?.GetService<IHttpContextAccessor>()?.HttpContext is HttpContext http)
                {
                    http.Items[PlatformAccessDefaults.FailureStatusItem] = exception.StatusCode;
                }

                return new CallToolResult
                {
                    IsError = true,
                    Content = [new TextContentBlock { Text = exception.Message }],
                };
            }
        };
    }
}
