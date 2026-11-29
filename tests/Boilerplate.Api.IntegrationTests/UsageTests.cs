namespace Boilerplate.Api.IntegrationTests;

/// <summary>What BoilerplateUsageClassifier bills through SimonAiLabs.Platform.Access.</summary>
public sealed class UsageTests
{
    [Fact]
    public async Task REST_calls_are_billed_under_their_endpoint_name_and_MCP_only_for_successful_tool_calls()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage rates = await client.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));
        using HttpResponseMessage calculation = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 1m, ratePercent = 19m });
        await McpRequests.SendAsync(client, "tools/list");
        await McpRequests.SendAsync(client, "tools/call", new JsonObject { ["name"] = "list_vat_rates", ["arguments"] = new JsonObject() });
        await McpRequests.SendAsync(client, "tools/call", new JsonObject
        {
            ["name"] = "calculate_vat",
            ["arguments"] = new JsonObject { ["netAmount"] = 1, ["ratePercent"] = 16 },
        });
        await factory.FlushUsageAsync();

        Assert.Equal(
            new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["ListVatRates"] = 1,
                ["CalculateVat"] = 1,
                ["mcp-tool-call"] = 1,
            },
            platform.Usage);
    }

    [Fact]
    public async Task A_per_tenant_rate_limit_from_the_package_answers_429_with_retry_after()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        factory.Settings["PlatformAccess:RequestsPerMinute"] = "1";
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        using HttpResponseMessage first = await client.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));
        using HttpResponseMessage second = await client.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        await Problems.AssertAsync(second, HttpStatusCode.TooManyRequests, "urn:boilerplate:problem:rate-limit-exceeded");
        Assert.NotNull(second.Headers.RetryAfter);
    }
}
