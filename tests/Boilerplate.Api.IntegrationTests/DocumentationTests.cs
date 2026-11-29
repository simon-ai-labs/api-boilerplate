namespace Boilerplate.Api.IntegrationTests;

public sealed class DocumentationTests : IClassFixture<BoilerplateApiFactory>
{
    private readonly BoilerplateApiFactory factory;

    public DocumentationTests(BoilerplateApiFactory factory) => this.factory = factory;

    [Fact]
    public async Task The_contract_declares_the_api_key_scheme_and_requires_it()
    {
        using HttpClient client = this.factory.CreateClient();

        JsonObject document = (await client.GetFromJsonAsync<JsonObject>(new Uri("/openapi/v1.json", UriKind.Relative)))!;

        JsonNode scheme = document["components"]!["securitySchemes"]!["ApiKey"]!;
        Assert.Equal("apiKey", scheme["type"]!.GetValue<string>());
        Assert.Equal("header", scheme["in"]!.GetValue<string>());
        Assert.Equal("X-API-Key", scheme["name"]!.GetValue<string>());
        Assert.NotNull(document["security"]![0]!["ApiKey"]);
    }

    [Fact]
    public async Task The_contract_lists_every_route_with_its_operation_id_and_summary()
    {
        using HttpClient client = this.factory.CreateClient();

        JsonObject document = (await client.GetFromJsonAsync<JsonObject>(new Uri("/openapi/v1.json", UriKind.Relative)))!;

        JsonObject paths = document["paths"]!.AsObject();
        Assert.Equal(["/v1/access", "/v1/vat/calculations", "/v1/vat/rates"], paths.Select(static path => path.Key).Order(StringComparer.Ordinal));
        Assert.Equal("CalculateVat", paths["/v1/vat/calculations"]!["post"]!["operationId"]!.GetValue<string>());
        Assert.False(string.IsNullOrWhiteSpace(paths["/v1/vat/calculations"]!["post"]!["summary"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Scalar_renders_the_reference()
    {
        using HttpClient client = this.factory.CreateClient();

        string page = await client.GetStringAsync(new Uri("/docs/", UriKind.Relative));

        Assert.Contains("Boilerplate API", page, StringComparison.Ordinal);
        Assert.Contains("openapi/v1.json", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_bare_host_leads_to_the_reference()
    {
        using HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using HttpResponseMessage response = await client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/docs", response.Headers.Location?.OriginalString);
    }
}
