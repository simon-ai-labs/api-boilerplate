namespace Boilerplate.Api.IntegrationTests;

public sealed class McpEndpointTests : IClassFixture<BoilerplateApiFactory>
{
    private readonly BoilerplateApiFactory factory;

    public McpEndpointTests(BoilerplateApiFactory factory) => this.factory = factory;

    [Fact]
    public async Task Initialize_names_the_server_and_offers_tools()
    {
        using HttpClient client = this.factory.CreateClient();

        (HttpStatusCode status, JsonObject? response) = await McpRequests.SendAsync(client, "initialize", new JsonObject
        {
            ["protocolVersion"] = "2025-06-18",
            ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "test", ["version"] = "1.0" },
        });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.NotNull(response!["result"]!["capabilities"]!["tools"]);
    }

    [Fact]
    public async Task The_tools_are_listed_with_their_annotations()
    {
        using HttpClient client = this.factory.CreateClient();

        (_, JsonObject? response) = await McpRequests.SendAsync(client, "tools/list");

        JsonArray tools = response!["result"]!["tools"]!.AsArray();
        Assert.Equal(["calculate_vat", "list_vat_rates"], tools.Select(static tool => tool!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal));
        Assert.All(tools, static tool => Assert.True(tool!["annotations"]!["readOnlyHint"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task A_tool_call_answers_the_same_numbers_as_the_REST_route()
    {
        using HttpClient client = this.factory.CreateClient();

        (_, JsonObject? response) = await McpRequests.SendAsync(client, "tools/call", new JsonObject
        {
            ["name"] = "calculate_vat",
            ["arguments"] = new JsonObject { ["netAmount"] = 100, ["ratePercent"] = 7 },
        });

        JsonNode result = response!["result"]!;
        Assert.Null(result["isError"]);
        Assert.Equal(107m, result["structuredContent"]!["grossAmount"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task A_business_rule_violation_is_a_tool_error_with_the_safe_message()
    {
        using HttpClient client = this.factory.CreateClient();

        (HttpStatusCode status, JsonObject? response) = await McpRequests.SendAsync(client, "tools/call", new JsonObject
        {
            ["name"] = "calculate_vat",
            ["arguments"] = new JsonObject { ["netAmount"] = 100, ["ratePercent"] = 16 },
        });

        Assert.Equal(HttpStatusCode.OK, status);
        JsonNode result = response!["result"]!;
        Assert.True(result["isError"]!.GetValue<bool>());
        Assert.Equal("The VAT rate must be one of 0, 7, 19.", result["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_failed_tool_call_is_not_counted_as_usage()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory keyed = new() { Platform = platform };
        using HttpClient client = keyed.CreateKeyedClient(FakePlatform.ValidKey);

        await McpRequests.SendAsync(client, "tools/call", new JsonObject
        {
            ["name"] = "calculate_vat",
            ["arguments"] = new JsonObject { ["netAmount"] = 100, ["ratePercent"] = 16 },
        });
        await keyed.FlushUsageAsync();

        Assert.Empty(platform.Usage);
    }
}
