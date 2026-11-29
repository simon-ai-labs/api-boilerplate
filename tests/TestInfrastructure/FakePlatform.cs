namespace Boilerplate.TestInfrastructure;

/// <summary>
/// Answers in place of <c>platform-service-api</c>. It is the primary handler of the platform
/// access package's own named client, so the package's key check, limits and usage report all run
/// unchanged; only the network is replaced.
/// </summary>
public sealed class FakePlatform : HttpMessageHandler
{
    /// <summary>A key the platform accepts.</summary>
    public const string ValidKey = "saie_live_valid";

    /// <summary>An active key of the same tenant whose plan includes no grant.</summary>
    public const string UngrantedKey = "saie_live_ungranted";

    /// <summary>The offer every active key belongs to.</summary>
    public const string Offer = "boilerplate-cloud";

    /// <summary>A key the platform knows but reports as inactive.</summary>
    public const string RevokedKey = "saie_live_revoked";

    /// <summary>The internal key the product sends to the platform.</summary>
    public const string InternalKey = "test-internal-key";

    /// <summary>The base URL the product is configured with.</summary>
    public const string BaseUrl = "https://platform.test";

    /// <summary>The tenant every valid key belongs to.</summary>
    public static readonly Guid Tenant = Guid.Parse("6f1c7c2e-0b5d-4f3a-9a7e-2d4b8c1e9f00");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ConcurrentQueue<string> keys = new();
    private readonly ConcurrentQueue<PlatformUsageReport> reports = new();

    /// <summary>When not <c>200</c>, the platform answers every introspection with this status.</summary>
    public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;

    /// <summary>The keys the product asked about, in order.</summary>
    public IReadOnlyList<string> Keys => [.. this.keys];

    /// <summary>The usage reports the product sent.</summary>
    public IReadOnlyList<PlatformUsageReport> Reports => [.. this.reports];

    /// <summary>The counted operations over every report, summed.</summary>
    public IReadOnlyDictionary<string, long> Usage =>
        this.reports.SelectMany(static report => report.Entries)
            .GroupBy(static entry => entry.Operation, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Sum(static entry => entry.Count), StringComparer.Ordinal);

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Assert.Equal(InternalKey, Assert.Single(request.Headers.GetValues(PlatformAccessDefaults.InternalKeyHeader)));
        string path = request.RequestUri!.AbsolutePath;

        if (path.EndsWith("/v1/internal/access/usage", StringComparison.Ordinal))
        {
            this.reports.Enqueue((await request.Content!.ReadFromJsonAsync<PlatformUsageReport>(Json, cancellationToken))!);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        Assert.EndsWith("/v1/internal/access/introspect", path, StringComparison.Ordinal);
        JsonObject question = (await request.Content!.ReadFromJsonAsync<JsonObject>(Json, cancellationToken))!;
        string key = question["apiKey"]!.GetValue<string>();
        string product = question["productCode"]!.GetValue<string>();
        this.keys.Enqueue(key);

        if (this.Status != HttpStatusCode.OK)
        {
            return new HttpResponseMessage(this.Status);
        }

        PlatformIntrospection answer = key switch
        {
            ValidKey => new PlatformIntrospection(true, Tenant, product, Offer, 1000, null, ["vat"]),
            UngrantedKey => new PlatformIntrospection(true, Tenant, product, Offer, 1000, null, []),
            _ => new PlatformIntrospection(false, null, null, null, null, null),
        };
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(answer, options: Json) };
    }
}
