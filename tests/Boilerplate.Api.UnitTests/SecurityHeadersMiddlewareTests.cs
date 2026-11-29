namespace Boilerplate.Api.UnitTests;

public sealed class SecurityHeadersMiddlewareTests
{
    [Fact]
    public void The_middleware_needs_the_rest_of_the_pipeline()
    {
        Assert.Throws<ArgumentNullException>(() => new SecurityHeadersMiddleware(null!));
    }

    [Fact]
    public async Task A_null_context_is_a_programming_error()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(null!));
    }
}
