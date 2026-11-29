namespace Boilerplate.Api.Middleware;

/// <summary>
/// The single place where a failure becomes an HTTP response (AGENTS.md section 5).
/// </summary>
/// <remarks>
/// Controllers and services contain no <c>try</c>. Everything they throw arrives here, is logged
/// exactly once and becomes a <c>ProblemDetails</c> whose status comes from the exception type.
/// The response never contains a stack trace or an inner exception message: only exceptions this
/// service authored, and the platform access package, contribute their message.
/// </remarks>
public sealed class GlobalExceptionMiddleware
{
    /// <summary>The media type of every error response.</summary>
    public const string ProblemContentType = "application/problem+json";

    /// <summary>The URN prefix of the <c>type</c> member.</summary>
    public const string ProblemTypePrefix = "urn:boilerplate:problem:";

    /// <summary>Status used when the client went away before the response was written.</summary>
    public const int ClientClosedRequest = 499;

    private static readonly JsonSerializerOptions ProblemJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly RequestDelegate next;
    private readonly ILogger<GlobalExceptionMiddleware> logger;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="logger">The logger that records the single error entry.</param>
    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);

        this.next = next;
        this.logger = logger;
    }

    /// <summary>Runs the pipeline and converts anything that escapes it.</summary>
    /// <param name="context">The request context.</param>
    /// <returns>A task that completes when the response is written.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await this.next(context).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await this.HandleAsync(context, exception).ConfigureAwait(false);
        }
    }

    /// <summary>Classifies an exception; exposed for the unit tests.</summary>
    /// <param name="exception">The exception.</param>
    /// <param name="clientAborted">Whether the client closed the connection.</param>
    /// <returns>The problem to answer with.</returns>
    internal static ProblemShape Describe(Exception exception, bool clientAborted)
    {
        if (clientAborted)
        {
            return new ProblemShape(ClientClosedRequest, "request-aborted", "The client closed the request.", "The client closed the request.", null);
        }

        return exception switch
        {
            RequestRejectedException rejected => new ProblemShape(
                rejected.StatusCode, rejected.ProblemType, rejected.Title, rejected.Message, rejected.ToValidationErrors()),
            BoilerplateException own => new ProblemShape(
                own.StatusCode, own.ProblemType, own.Title, own.Message, null),

            // 401 api-key-rejected, 403 api-key-scope-insufficient, 429 rate/concurrency limit,
            // 503 api-key-check-unavailable. The message never contains the key or the platform URL.
            PlatformAccessException access => new ProblemShape(
                access.StatusCode, access.Code, access.Title, access.Message, null)
            {
                RetryAfter = access.RetryAfter,
            },
            BadHttpRequestException bad => new ProblemShape(
                bad.StatusCode, "malformed-request", "The request could not be read.", "The request could not be read.", null),
            JsonException => new ProblemShape(
                StatusCodes.Status400BadRequest, "malformed-json", "The request body is not valid JSON.", "The request body could not be parsed as JSON.", null),
            _ => new ProblemShape(
                StatusCodes.Status500InternalServerError, "unexpected-error", "An unexpected error occurred.", "The request could not be completed.", null),
        };
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        bool clientAborted = exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested;
        ProblemShape shape = Describe(exception, clientAborted);
        string method = context.Request.Method;
        string? path = context.Request.Path.Value;
        string? exceptionType = exception.GetType().FullName;

        // Exactly one log entry per failure: route, status, problem type and exception type.
        // Never the message of a foreign exception, never the body, never a key.
        if (shape.Status >= StatusCodes.Status500InternalServerError)
        {
            this.logger.LogError(
                exception,
                "Request {Method} {Path} failed with {Status} {ProblemType} ({ExceptionType}).",
                method,
                path,
                shape.Status,
                shape.ProblemType,
                exceptionType);
        }
        else if (this.logger.IsEnabled(LogLevel.Information))
        {
            this.logger.LogInformation(
                "Request {Method} {Path} answered {Status} {ProblemType} ({ExceptionType}).",
                method,
                path,
                shape.Status,
                shape.ProblemType,
                exceptionType);
        }

        if (context.Response.HasStarted || clientAborted)
        {
            return;
        }

        ProblemDetails problem = shape.Errors is null ? new ProblemDetails() : new ValidationProblemDetails(shape.Errors);
        problem.Status = shape.Status;
        problem.Title = shape.Title;
        problem.Type = ProblemTypePrefix + shape.ProblemType;
        problem.Detail = shape.Detail;
        problem.Instance = context.Request.Path.Value;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        context.Response.Clear();
        context.Response.StatusCode = shape.Status;
        context.Response.ContentType = ProblemContentType;
        if (shape.RetryAfter is TimeSpan retryAfter)
        {
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        await JsonSerializer.SerializeAsync(context.Response.Body, problem, problem.GetType(), ProblemJson, context.RequestAborted).ConfigureAwait(false);
    }
}
