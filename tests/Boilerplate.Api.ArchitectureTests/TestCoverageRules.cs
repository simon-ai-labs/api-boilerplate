namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md sections 7 and 8: every controller and service has its tests.</summary>
public sealed class TestCoverageRules
{
    [Fact]
    public void Every_controller_and_service_has_a_unit_test_class()
    {
        HashSet<string> testFiles = [.. RepositorySources.All
            .Where(static file => file.RelativePath.StartsWith("tests/Boilerplate.Api.UnitTests/", StringComparison.Ordinal))
            .Select(static file => file.FileName)];

        string[] missing = [.. RepositorySources.InFolder("Controllers").Concat(RepositorySources.InFolder("Services"))
            .Select(static file => Path.GetFileNameWithoutExtension(file.FileName) + "Tests.cs")
            .Where(name => !testFiles.Contains(name))];

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_REST_route_is_called_by_an_integration_test()
    {
        string integration = string.Concat(RepositorySources.All
            .Where(static file => file.RelativePath.StartsWith("tests/Boilerplate.Api.IntegrationTests/", StringComparison.Ordinal))
            .Select(static file => file.Root.ToFullString()));

        string[] missing = [.. RepositorySources.InFolder("Controllers")
            .SelectMany(static file =>
            {
                string prefix = file.Nodes<AttributeSyntax>()
                    .Where(static attribute => attribute.Name.ToString() == "Route")
                    .Select(static attribute => Literal(attribute))
                    .FirstOrDefault() ?? string.Empty;
                return file.Nodes<AttributeSyntax>()
                    .Where(static attribute => attribute.Name.ToString().StartsWith("Http", StringComparison.Ordinal))
                    .Select(attribute => ("/" + prefix + "/" + Literal(attribute)).TrimEnd('/'));
            })
            .Where(route => !integration.Contains(route, StringComparison.Ordinal))];

        Assert.Empty(missing);
    }

    private static string? Literal(AttributeSyntax attribute) =>
        attribute.ArgumentList?.Arguments.Select(static argument => argument.Expression).OfType<LiteralExpressionSyntax>().FirstOrDefault()?.Token.ValueText;
}
