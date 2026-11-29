namespace Boilerplate.Api.UnitTests;

public sealed class GlobalExceptionMiddlewareTests
{
    public static TheoryData<Exception, int, string> Mappings => new()
    {
        { new RequestRejectedException("ratePercent", "bad rate"), 400, "request-rejected" },
        { new BadHttpRequestException("unreadable", 413), 413, "malformed-request" },
        { new JsonException("broken"), 400, "malformed-json" },
        { new InvalidOperationException("secret detail"), 500, "unexpected-error" },
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void Describe_maps_each_exception_type_to_its_status_and_problem_type(Exception exception, int status, string type)
    {
        ProblemShape shape = GlobalExceptionMiddleware.Describe(exception, clientAborted: false);

        Assert.Equal(status, shape.Status);
        Assert.Equal(type, shape.ProblemType);
    }

    [Fact]
    public void A_foreign_exception_never_contributes_its_message()
    {
        ProblemShape shape = GlobalExceptionMiddleware.Describe(new InvalidOperationException("connection string=secret"), clientAborted: false);

        Assert.DoesNotContain("secret", shape.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void A_rejection_carries_its_member_error()
    {
        ProblemShape shape = GlobalExceptionMiddleware.Describe(new RequestRejectedException("ratePercent", "bad rate"), clientAborted: false);

        Assert.Equal(["bad rate"], shape.Errors!["ratePercent"]);
    }

    [Fact]
    public void An_own_exception_without_member_maps_through_the_base_type()
    {
        ProblemShape shape = GlobalExceptionMiddleware.Describe(new ConflictException(), clientAborted: false);

        Assert.Equal(409, shape.Status);
        Assert.Equal("conflict", shape.ProblemType);
        Assert.Null(shape.Errors);
    }

    [Fact]
    public void A_client_abort_wins_over_the_exception_type()
    {
        Assert.Equal(499, GlobalExceptionMiddleware.Describe(new OperationCanceledException(), clientAborted: true).Status);
    }

    [Fact]
    public async Task A_failure_becomes_a_problem_document_with_trace_id()
    {
        DefaultHttpContext context = NewContext("/v1/vat/calculations");
        GlobalExceptionMiddleware middleware = new(_ => throw new RequestRejectedException("ratePercent", "bad rate"), NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
        Assert.Equal(GlobalExceptionMiddleware.ProblemContentType, context.Response.ContentType);
        using JsonDocument body = ReadBody(context);
        Assert.Equal("urn:boilerplate:problem:request-rejected", body.RootElement.GetProperty("type").GetString());
        Assert.Equal("/v1/vat/calculations", body.RootElement.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal("bad rate", body.RootElement.GetProperty("errors").GetProperty("ratePercent")[0].GetString());
    }

    [Fact]
    public async Task An_unexpected_failure_is_a_500_without_details()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        GlobalExceptionMiddleware middleware = new(_ => throw new InvalidOperationException("secret"), NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        using JsonDocument body = ReadBody(context);
        Assert.DoesNotContain("secret", body.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.False(body.RootElement.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task A_retryable_failure_carries_retry_after()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        GlobalExceptionMiddleware middleware = new(_ => throw new PlatformAccessUnavailableException(), NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(503, context.Response.StatusCode);
        Assert.Equal("5", context.Response.Headers.RetryAfter.ToString());
    }

    [Fact]
    public async Task Nothing_is_written_when_the_client_went_away()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        using CancellationTokenSource aborted = new();
        await aborted.CancelAsync();
        context.RequestAborted = aborted.Token;
        GlobalExceptionMiddleware middleware = new(_ => throw new OperationCanceledException(), NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task Nothing_is_written_once_the_response_has_started()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        context.Features.Set<IHttpResponseFeature>(new StartedResponse());
        GlobalExceptionMiddleware middleware = new(_ => throw new InvalidOperationException(), NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task A_successful_request_passes_through_untouched()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        GlobalExceptionMiddleware middleware = new(static c => { c.Response.StatusCode = 204; return Task.CompletedTask; }, NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(204, context.Response.StatusCode);
    }

    [Fact]
    public async Task Information_logging_switched_off_still_answers()
    {
        DefaultHttpContext context = NewContext("/v1/x");
        ILogger<GlobalExceptionMiddleware> logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(false);
        GlobalExceptionMiddleware middleware = new(_ => throw new RequestRejectedException("a", "b"), logger);

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
    }

    [Fact]
    public void The_middleware_needs_its_dependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new GlobalExceptionMiddleware(null!, NullLogger<GlobalExceptionMiddleware>.Instance));
        Assert.Throws<ArgumentNullException>(() => new GlobalExceptionMiddleware(_ => Task.CompletedTask, null!));
    }

    private static DefaultHttpContext NewContext(string path)
    {
        DefaultHttpContext context = new();
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static JsonDocument ReadBody(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        return JsonDocument.Parse(context.Response.Body);
    }

    private sealed class ConflictException() : BoilerplateException("already exists")
    {
        public override int StatusCode => 409;

        public override string ProblemType => "conflict";

        public override string Title => "Conflict.";
    }

    private sealed class StartedResponse : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
