namespace Boilerplate.Api.IntegrationTests;

public sealed class PlatformAccessTests
{
    private static readonly Uri Calculations = new("/v1/vat/calculations", UriKind.Relative);

    [Fact]
    public async Task Without_a_key_a_route_is_refused_before_anything_runs()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 19m });

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "urn:boilerplate:problem:api-key-rejected");
        Assert.Empty(platform.Keys);
    }

    [Fact]
    public async Task A_valid_key_is_checked_with_the_platform_and_the_call_is_counted()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 19m });
        await factory.FlushUsageAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([FakePlatform.ValidKey], platform.Keys);
        PlatformUsageReport report = Assert.Single(platform.Reports);
        Assert.Equal("boilerplate-api", report.ProductCode);
        Assert.Equal(FakePlatform.Tenant, Assert.Single(report.Entries).TenantId);
    }

    [Fact]
    public async Task A_key_the_platform_refuses_is_a_401_that_does_not_repeat_the_key()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.RevokedKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 19m });

        JsonObject problem = await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "urn:boilerplate:problem:api-key-rejected");
        Assert.DoesNotContain(FakePlatform.RevokedKey, problem.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_platform_failure_is_a_retryable_503_not_a_refused_key()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform { Status = HttpStatusCode.InternalServerError } };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 19m });

        JsonObject problem = await Problems.AssertAsync(response, HttpStatusCode.ServiceUnavailable, "urn:boilerplate:problem:api-key-check-unavailable");
        Assert.Equal(TimeSpan.FromSeconds(5), response.Headers.RetryAfter?.Delta);
        Assert.DoesNotContain("platform.test", problem.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_rejected_call_is_not_counted()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 16m });
        await factory.FlushUsageAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(platform.Usage);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/docs/")]
    public async Task Health_contract_and_documentation_need_no_key(string path)
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(platform.Keys);
    }

    [Fact]
    public async Task The_MCP_endpoint_needs_a_key_as_well()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        using HttpClient client = factory.CreateClient();

        (HttpStatusCode status, _) = await McpRequests.SendAsync(client, "tools/list");

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task With_keys_off_a_request_that_sends_a_key_is_refused_instead_of_silently_served()
    {
        using BoilerplateApiFactory factory = new();
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(Calculations, new { netAmount = 1m, ratePercent = 19m });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void The_shipped_configuration_refuses_to_start_without_a_platform_key()
    {
        using ShippedConfigurationFactory factory = new();

        Exception failure = Assert.ThrowsAny<Exception>(factory.CreateClient);
        Assert.Contains("PlatformAccess:InternalKey", failure.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The application exactly as shipped: keys on, no internal key configured.</summary>
    private sealed class ShippedConfigurationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Production");
    }
}
