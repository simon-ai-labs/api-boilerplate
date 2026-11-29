namespace Boilerplate.Api.EndToEndTests;

/// <summary>
/// One instance of the API on a real Kestrel port for the whole test class, with API keys on.
/// </summary>
public sealed class RunningApi : IDisposable
{
    public RunningApi()
    {
        this.Factory = new BoilerplateApiFactory { Platform = this.Platform };
        this.Factory.UseKestrel(0);
        this.Factory.StartServer();
        this.BaseAddress = this.Factory.ClientOptions.BaseAddress;
    }

    public FakePlatform Platform { get; } = new();

    public BoilerplateApiFactory Factory { get; }

    /// <summary>The address Kestrel listens on, for example <c>http://127.0.0.1:41234/</c>.</summary>
    public Uri BaseAddress { get; }

    /// <summary>A client over TCP, as a customer has it, sending <paramref name="apiKey"/> if given.</summary>
    public HttpClient CreateClient(string? apiKey = null)
    {
        HttpClient client = new() { BaseAddress = this.BaseAddress };
        if (apiKey is not null)
        {
            client.DefaultRequestHeaders.Add(PlatformAccessDefaults.ApiKeyHeader, apiKey);
        }

        return client;
    }

    /// <summary>Connects the official MCP client to <c>/mcp</c> with <paramref name="apiKey"/>.</summary>
    public async Task<McpClient> ConnectMcpAsync(string apiKey)
    {
        HttpClientTransport transport = new(new HttpClientTransportOptions
        {
            Endpoint = new Uri(this.BaseAddress, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [PlatformAccessDefaults.ApiKeyHeader] = apiKey,
            },
        });

        return await McpClient.CreateAsync(transport);
    }

    public void Dispose() => this.Factory.Dispose();
}
