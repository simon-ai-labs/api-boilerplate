namespace Boilerplate.Api.UnitTests;

public sealed class McpPlatformAccessFilterTests
{
    [Fact]
    public void Both_filters_need_a_next_handler()
    {
        Assert.Throws<ArgumentNullException>(() => McpPlatformAccessFilter.ListTools(null!));
        Assert.Throws<ArgumentNullException>(() => McpPlatformAccessFilter.CallTool(null!));
    }

    [Fact]
    public void The_grants_the_product_sells_include_every_grant_it_requires()
    {
        Assert.Equal([BoilerplateGrants.Vat], BoilerplateGrants.Sellable);
    }
}
