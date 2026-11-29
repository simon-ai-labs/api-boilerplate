namespace Boilerplate.Api.IntegrationTests;

/// <summary>The headers SecurityHeadersMiddleware puts on every answer (found by the DAST scan).</summary>
public sealed class SecurityHeaderTests : IClassFixture<BoilerplateApiFactory>
{
    private readonly BoilerplateApiFactory factory;

    public SecurityHeaderTests(BoilerplateApiFactory factory) => this.factory = factory;

    [Fact]
    public async Task A_success_carries_the_security_headers()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));

        AssertHeaders(response);
    }

    [Fact]
    public async Task A_problem_from_the_central_middleware_carries_them_as_well()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 1m, ratePercent = 16m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertHeaders(response);
    }

    private static void AssertHeaders(HttpResponseMessage response)
    {
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }
}
