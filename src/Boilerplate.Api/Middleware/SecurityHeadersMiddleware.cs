namespace Boilerplate.Api.Middleware;

/// <summary>
/// Sets the response headers every answer carries, success and problem alike: no MIME sniffing,
/// no framing, no referrer. Registered first and applied when the response starts, so the
/// <c>Response.Clear()</c> of <see cref="GlobalExceptionMiddleware"/> cannot remove them.
/// </summary>
/// <remarks>
/// There is no <c>Content-Security-Policy</c> here: the Scalar page at <c>/docs</c> runs its own
/// bundled scripts, and a policy strict enough to be worth having would break it.
/// </remarks>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate next;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">The rest of the pipeline.</param>
    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(next);
        this.next = next;
    }

    /// <summary>Registers the headers and runs the pipeline.</summary>
    /// <param name="context">The request context.</param>
    /// <returns>A task that completes with the pipeline.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.OnStarting(static state =>
        {
            IHeaderDictionary headers = ((HttpResponse)state).Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            return Task.CompletedTask;
        }, context.Response);

        return this.next(context);
    }
}
