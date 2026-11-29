namespace Boilerplate.Api.Middleware;

/// <summary>
/// What <see cref="GlobalExceptionMiddleware"/> is for REST, this filter is for MCP tool calls: a
/// <see cref="BoilerplateException"/> or <see cref="PlatformAccessException"/> thrown by a tool or by
/// <see cref="McpPlatformAccessFilter"/> becomes a tool result with <c>isError: true</c> and the
/// caller-safe message, instead of the SDK's generic error text.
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
                return Fail(context, exception.StatusCode, exception.Message);
            }
            catch (PlatformAccessException exception)
            {
                return Fail(context, exception.StatusCode, exception.Message);
            }
        };
    }

    private static CallToolResult Fail(MessageContext context, int status, string message)
    {
        if (context.Services?.GetService<IHttpContextAccessor>()?.HttpContext is HttpContext http)
        {
            http.Items[PlatformAccessDefaults.FailureStatusItem] = status;
        }

        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = message }],
        };
    }
}
