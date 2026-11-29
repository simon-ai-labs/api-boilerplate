namespace Boilerplate.TestInfrastructure;

/// <summary>
/// Hosts the real application: the composition of <see cref="Program"/>, its middleware order,
/// JSON contract, model binding and MCP transport. Nothing is replaced except the network to the
/// platform, and only when a test sets <see cref="Platform"/>.
/// </summary>
/// <remarks>
/// API keys are off by default, because the shipped configuration refuses to start without a
/// platform. A test that sets <see cref="Platform"/> switches them on against that double.
/// </remarks>
public sealed class BoilerplateApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Answers in place of the platform; setting it switches API keys on.</summary>
    public FakePlatform? Platform { get; init; }

    /// <summary>Extra configuration values, applied last.</summary>
    public Dictionary<string, string> Settings { get; } = new(StringComparer.Ordinal);

    /// <summary>Creates a client that sends <paramref name="apiKey"/> in <c>X-API-Key</c>.</summary>
    /// <param name="apiKey">The key.</param>
    /// <returns>The client.</returns>
    public HttpClient CreateKeyedClient(string apiKey)
    {
        HttpClient client = this.CreateClient();
        client.DefaultRequestHeaders.Add(PlatformAccessDefaults.ApiKeyHeader, apiKey);
        return client;
    }

    /// <summary>Sends the counted usage to the platform now instead of on the next timer tick.</summary>
    /// <returns>A task that completes when the report was sent.</returns>
    public Task FlushUsageAsync() =>
        this.Services.GetRequiredService<PlatformUsageFlushService>().FlushAsync(CancellationToken.None);

    /// <inheritdoc/>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Keeps appsettings.Development.json out of the tests.
        builder.UseEnvironment("Testing");

        if (this.Platform is FakePlatform platform)
        {
            builder.UseSetting("PlatformAccess:Enabled", "true");
            builder.UseSetting("PlatformAccess:PlatformBaseUrl", FakePlatform.BaseUrl);
            builder.UseSetting("PlatformAccess:InternalKey", FakePlatform.InternalKey);
            builder.ConfigureServices(services => services
                .AddHttpClient(PlatformAccessDefaults.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => platform));
        }
        else
        {
            builder.UseSetting("PlatformAccess:Enabled", "false");
        }

        foreach (KeyValuePair<string, string> setting in this.Settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }
    }
}
