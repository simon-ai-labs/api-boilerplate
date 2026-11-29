namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md section 5: exactly two places may catch.</summary>
public sealed class ExceptionHandlingRules
{
    private static readonly string[] Boundaries =
    [
        SourceFile.ApiProject + "Middleware/GlobalExceptionMiddleware.cs",
        SourceFile.ApiProject + "Middleware/McpToolErrorFilter.cs",
    ];

    [Fact]
    public void Only_the_central_boundaries_contain_try()
    {
        string[] violations = [.. RepositorySources.Api
            .Where(static file => file.Nodes<TryStatementSyntax>().Any())
            .Select(static file => file.RelativePath)
            .Except(Boundaries, StringComparer.Ordinal)];

        Assert.Empty(violations);
    }

    [Fact]
    public void Both_boundaries_still_exist()
    {
        Assert.All(Boundaries, static boundary => Assert.Contains(RepositorySources.Api, file => file.RelativePath == boundary));
    }
}
