namespace Boilerplate.Api.UnitTests;

public sealed class McpToolErrorFilterTests
{
    [Fact]
    public void The_filter_needs_a_next_handler()
    {
        Assert.Throws<ArgumentNullException>(() => McpToolErrorFilter.Create(null!));
    }
}
