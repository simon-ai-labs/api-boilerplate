namespace Boilerplate.Api.UnitTests;

public sealed class BoilerplateUsageClassifierTests
{
    private readonly BoilerplateUsageClassifier classifier = new();

    [Fact]
    public async Task A_named_endpoint_counts_under_its_name()
    {
        Assert.Equal("CalculateVat", await this.classifier.ClassifyAsync(WithEndpoint("/v1/vat/calculations", "CalculateVat")));
    }

    [Fact]
    public async Task An_endpoint_without_name_or_on_the_free_list_is_not_billed()
    {
        Assert.Null(await this.classifier.ClassifyAsync(WithEndpoint("/v1/x", name: null)));
        Assert.Null(await this.classifier.ClassifyAsync(WithEndpoint("/v1/access", "GetAccess")));
        Assert.Null(await this.classifier.ClassifyAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task An_MCP_request_counts_as_a_tool_call_only_when_one_succeeded()
    {
        DefaultHttpContext context = WithEndpoint("/mcp", name: null);
        context.Response.StatusCode = 200;

        Assert.Equal(BoilerplateUsageClassifier.McpToolCallOperation, await this.classifier.ClassifyAsync(context));
        Assert.False(this.classifier.Succeeded(context));

        context.Items[BoilerplateUsageClassifier.ToolCallSucceededItem] = true;
        Assert.True(this.classifier.Succeeded(context));
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(400, false)]
    public void A_REST_call_counts_only_with_a_2xx_outcome(int status, bool counted)
    {
        DefaultHttpContext context = WithEndpoint("/v1/vat/calculations", "CalculateVat");
        context.Response.StatusCode = status;

        Assert.Equal(counted, this.classifier.Succeeded(context));
    }

    [Fact]
    public async Task A_null_context_is_a_programming_error()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => this.classifier.ClassifyAsync(null!).AsTask());
        Assert.Throws<ArgumentNullException>(() => this.classifier.Succeeded(null!));
    }

    private static DefaultHttpContext WithEndpoint(string path, string? name)
    {
        DefaultHttpContext context = new();
        context.Request.Path = path;
        EndpointMetadataCollection metadata = name is null ? new() : new(new EndpointNameMetadata(name));
        context.SetEndpoint(new Endpoint(null, metadata, name));
        return context;
    }
}
