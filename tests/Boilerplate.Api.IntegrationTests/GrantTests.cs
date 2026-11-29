namespace Boilerplate.Api.IntegrationTests;

/// <summary>The grants of SimonAiLabs.Platform.Access on REST and MCP.</summary>
public sealed class GrantTests
{
    [Fact]
    public async Task A_key_without_the_grant_is_refused_with_403_on_REST_and_not_billed()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.UngrantedKey);

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 1m, ratePercent = 19m });
        await factory.FlushUsageAsync();

        JsonObject problem = await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "urn:boilerplate:problem:api-key-scope-insufficient");
        Assert.Contains("'vat'", problem["detail"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Empty(platform.Usage);
    }

    [Fact]
    public async Task A_key_without_the_grant_sees_no_VAT_tools()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        using HttpClient ungranted = factory.CreateKeyedClient(FakePlatform.UngrantedKey);
        using HttpClient granted = factory.CreateKeyedClient(FakePlatform.ValidKey);

        (_, JsonObject? hidden) = await McpRequests.SendAsync(ungranted, "tools/list");
        (_, JsonObject? shown) = await McpRequests.SendAsync(granted, "tools/list");

        Assert.Empty(hidden!["result"]!["tools"]!.AsArray());
        Assert.Equal(2, shown!["result"]!["tools"]!.AsArray().Count);
    }

    [Fact]
    public async Task A_key_without_the_grant_cannot_call_a_VAT_tool()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.UngrantedKey);

        (HttpStatusCode status, JsonObject? response) = await McpRequests.SendAsync(client, "tools/call", new JsonObject
        {
            ["name"] = "list_vat_rates",
            ["arguments"] = new JsonObject(),
        });
        await factory.FlushUsageAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(response!["result"]!["isError"]!.GetValue<bool>());
        Assert.Contains("'vat'", response["result"]!["content"]![0]!["text"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Empty(platform.Usage);
    }
}
