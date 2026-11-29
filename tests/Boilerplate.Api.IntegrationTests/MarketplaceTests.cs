namespace Boilerplate.Api.IntegrationTests;

/// <summary>The Google Cloud Marketplace forwarding of SimonAiLabs.Platform.Access.</summary>
public sealed class MarketplaceTests
{
    [Fact]
    public async Task Off_by_default_no_marketplace_route_exists()
    {
        using BoilerplateApiFactory factory = new();
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using HttpResponseMessage response = await client.PostAsync(new Uri("/marketplace/signup", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Switched_on_signup_is_forwarded_to_the_platform_with_the_method_kept_and_the_root_goes_to_the_portal()
    {
        using BoilerplateApiFactory factory = new() { Platform = new FakePlatform() };
        factory.Settings["PlatformAccess:Marketplace:Enabled"] = "true";
        factory.Settings["PlatformAccess:Marketplace:RedirectRoot"] = "true";
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using HttpResponseMessage signup = await client.PostAsync(new Uri("/marketplace/signup", UriKind.Relative), null);
        using HttpResponseMessage root = await client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.TemporaryRedirect, signup.StatusCode);
        Assert.Equal(FakePlatform.BaseUrl + "/marketplace/signup", signup.Headers.Location!.AbsoluteUri);
        Assert.Equal(HttpStatusCode.Redirect, root.StatusCode);
        Assert.Contains("/portal", root.Headers.Location!.AbsoluteUri, StringComparison.Ordinal);
    }
}
