namespace Boilerplate.Api.IntegrationTests;

/// <summary><c>GET /v1/access</c>: the calling key as SimonAiLabs.Platform.Access attached it.</summary>
public sealed class AccessEndpointTests
{
    [Fact]
    public async Task With_a_key_the_tenant_offer_quota_and_grants_are_returned_and_not_billed()
    {
        FakePlatform platform = new();
        using BoilerplateApiFactory factory = new() { Platform = platform };
        using HttpClient client = factory.CreateKeyedClient(FakePlatform.ValidKey);

        JsonObject body = (await client.GetFromJsonAsync<JsonObject>(new Uri("/v1/access", UriKind.Relative)))!;
        await factory.FlushUsageAsync();

        Assert.True(body["keysEnabled"]!.GetValue<bool>());
        Assert.Equal(FakePlatform.Tenant, body["tenantId"]!.GetValue<Guid>());
        Assert.Equal("boilerplate-api", body["productCode"]!.GetValue<string>());
        Assert.Equal(FakePlatform.Offer, body["offerCode"]!.GetValue<string>());
        Assert.Equal(1000, body["monthlyQuota"]!.GetValue<int>());
        Assert.Equal("[\"vat\"]", body["grants"]!.ToJsonString());
        Assert.Empty(platform.Usage);
    }

    [Fact]
    public async Task With_keys_off_the_deployment_says_so()
    {
        using BoilerplateApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        JsonObject body = (await client.GetFromJsonAsync<JsonObject>(new Uri("/v1/access", UriKind.Relative)))!;

        Assert.False(body["keysEnabled"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Without_a_key_it_is_refused_like_every_route()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/access", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
