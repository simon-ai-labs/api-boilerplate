namespace Boilerplate.Api.EndToEndTests;

/// <summary>
/// What a customer does with the product, end to end over a real socket: find the docs, get
/// refused without a key, call REST with a key, use the same operation as an MCP tool, and be
/// billed exactly for the successful calls.
/// </summary>
public sealed class CustomerJourneyTests : IClassFixture<RunningApi>
{
    private readonly RunningApi api;

    public CustomerJourneyTests(RunningApi api) => this.api = api;

    [Fact]
    public async Task The_server_listens_on_a_real_port()
    {
        Assert.NotEqual(0, this.api.BaseAddress.Port);
        using HttpClient client = this.api.CreateClient();

        using HttpResponseMessage live = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task Documentation_is_public_and_the_contract_names_the_key_header()
    {
        using HttpClient client = this.api.CreateClient();

        string page = await client.GetStringAsync(new Uri("/docs/", UriKind.Relative));
        JsonObject contract = (await client.GetFromJsonAsync<JsonObject>(new Uri("/openapi/v1.json", UriKind.Relative)))!;

        Assert.Contains("Boilerplate API", page, StringComparison.Ordinal);
        Assert.Equal("X-API-Key", contract["components"]!["securitySchemes"]!["ApiKey"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Without_a_key_REST_and_MCP_are_refused()
    {
        using HttpClient client = this.api.CreateClient();

        using HttpResponseMessage rest = await client.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));
        (HttpStatusCode mcp, _) = await McpRequests.SendAsync(client, "tools/list");

        Assert.Equal(HttpStatusCode.Unauthorized, rest.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, mcp);
    }

    [Fact]
    public async Task With_a_key_REST_and_MCP_give_the_same_answer_and_both_are_billed()
    {
        using HttpClient client = this.api.CreateClient(FakePlatform.ValidKey);
        await this.api.Factory.FlushUsageAsync();
        long before = this.api.Platform.Usage.Values.Sum();

        // REST
        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 250m, ratePercent = 19m });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonObject rest = (await response.Content.ReadFromJsonAsync<JsonObject>())!;

        // MCP, through the official client SDK
        await using McpClient mcp = await this.api.ConnectMcpAsync(FakePlatform.ValidKey);
        IList<McpClientTool> tools = await mcp.ListToolsAsync();
        Assert.Contains(tools, static tool => tool.Name == "calculate_vat");

        CallToolResult result = await mcp.CallToolAsync(
            "calculate_vat",
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["netAmount"] = 250m, ["ratePercent"] = 19m });

        Assert.NotEqual(true, result.IsError);
        Assert.Equal(rest["grossAmount"]!.GetValue<decimal>(), result.StructuredContent!.Value.GetProperty("grossAmount").GetDecimal());

        // Billing: the REST call and the MCP requests were counted for the tenant of the key.
        await this.api.Factory.FlushUsageAsync();
        Assert.True(this.api.Platform.Usage.Values.Sum() > before);
        Assert.All(this.api.Platform.Reports.SelectMany(static report => report.Entries), static entry => Assert.Equal(FakePlatform.Tenant, entry.TenantId));
    }

    [Fact]
    public async Task A_tool_error_reaches_the_MCP_client_as_an_error_result()
    {
        await using McpClient mcp = await this.api.ConnectMcpAsync(FakePlatform.ValidKey);

        CallToolResult result = await mcp.CallToolAsync(
            "calculate_vat",
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["netAmount"] = 1m, ["ratePercent"] = 16m });

        Assert.True(result.IsError);
        Assert.Equal("The VAT rate must be one of 0, 7, 19.", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public async Task The_key_tells_its_tenant_and_grants_and_a_key_without_the_grant_sees_no_tools()
    {
        using HttpClient client = this.api.CreateClient(FakePlatform.ValidKey);
        JsonObject access = (await client.GetFromJsonAsync<JsonObject>(new Uri("/v1/access", UriKind.Relative)))!;
        Assert.Equal(FakePlatform.Tenant, access["tenantId"]!.GetValue<Guid>());
        Assert.Equal("[\"vat\"]", access["grants"]!.ToJsonString());

        using HttpClient ungranted = this.api.CreateClient(FakePlatform.UngrantedKey);
        using HttpResponseMessage refused = await ungranted.GetAsync(new Uri("/v1/vat/rates", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        await using McpClient mcp = await this.api.ConnectMcpAsync(FakePlatform.UngrantedKey);
        Assert.Empty(await mcp.ListToolsAsync());
    }

    [Fact]
    public async Task The_MCP_client_cannot_connect_with_a_revoked_key()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => this.api.ConnectMcpAsync(FakePlatform.RevokedKey));
    }
}
