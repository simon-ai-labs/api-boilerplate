namespace Boilerplate.Api.UnitTests;

public sealed class AccessServiceTests
{
    [Fact]
    public void Without_an_access_the_deployment_reports_keys_off()
    {
        AccessResponse response = new AccessService().Describe(null);

        Assert.False(response.KeysEnabled);
        Assert.Null(response.TenantId);
        Assert.Empty(response.Grants);
    }

    [Fact]
    public void An_access_is_described_with_its_grants_sorted()
    {
        Guid tenant = Guid.NewGuid();
        DateTimeOffset until = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        PlatformAccess access = new(tenant, "boilerplate-api", "cloud", 500, until, new HashSet<string>(["vat", "admin"], StringComparer.Ordinal));

        AccessResponse response = new AccessService().Describe(access);

        Assert.Equal(new AccessResponse(true, tenant, "boilerplate-api", "cloud", 500, until, response.Grants), response);
        Assert.Equal(["admin", "vat"], response.Grants);
    }
}
