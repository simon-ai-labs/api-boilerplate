namespace Boilerplate.Api.IntegrationTests;

public sealed class VatEndpointTests : IClassFixture<BoilerplateApiFactory>
{
    private readonly BoilerplateApiFactory factory;

    public VatEndpointTests(BoilerplateApiFactory factory) => this.factory = factory;

    [Fact]
    public async Task The_rates_are_listed()
    {
        using HttpClient client = this.factory.CreateClient();

        JsonObject body = (await client.GetFromJsonAsync<JsonObject>(new Uri("/v1/vat/rates", UriKind.Relative)))!;

        Assert.Equal("[0,7,19]", body["rates"]!.ToJsonString());
    }

    [Fact]
    public async Task A_calculation_answers_with_the_rounded_amounts()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 0.05m, ratePercent = 19m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonObject body = (await response.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.Equal(0.01m, body["vatAmount"]!.GetValue<decimal>());
        Assert.Equal(0.06m, body["grossAmount"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task A_rate_that_breaks_the_business_rule_is_a_400_problem_from_the_central_middleware()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 100m, ratePercent = 16m });

        JsonObject problem = await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "urn:boilerplate:problem:request-rejected");
        Assert.NotNull(problem["errors"]!["ratePercent"]);
    }

    [Fact]
    public async Task A_missing_member_is_a_400_from_model_validation()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = 100m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonObject problem = (await response.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.NotNull(problem["errors"]!["RatePercent"]);
    }

    [Fact]
    public async Task A_negative_amount_is_refused_by_model_validation()
    {
        using HttpClient client = this.factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri("/v1/vat/calculations", UriKind.Relative), new { netAmount = -1m, ratePercent = 19m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Malformed_json_is_a_400_and_never_a_500()
    {
        using HttpClient client = this.factory.CreateClient();
        using StringContent content = new("{ not json", System.Text.Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.PostAsync(new Uri("/v1/vat/calculations", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
