namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md section 6: every business route and MCP tool class names its grant.</summary>
public sealed class GrantRules
{
    /// <summary>Controllers that describe the key itself and do no business work.</summary>
    private static readonly string[] WithoutGrant = ["AccessController"];

    [Fact]
    public void Every_controller_and_tool_class_requires_a_platform_grant()
    {
        string[] missing = [.. RepositorySources.InFolder("Controllers")
            .SelectMany(static file => file.Nodes<ClassDeclarationSyntax>())
            .Where(static type => !WithoutGrant.Contains(type.Identifier.ValueText, StringComparer.Ordinal))
            .Where(static type => !type.AttributeLists.SelectMany(static list => list.Attributes)
                .Any(static attribute => attribute.Name.ToString() == "RequirePlatformGrant"))
            .Select(static type => type.Identifier.ValueText)];

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_grant_is_named_through_BoilerplateGrants()
    {
        string[] literal = [.. RepositorySources.Api
            .SelectMany(static file => file.Nodes<AttributeSyntax>().Select(attribute => (file, attribute)))
            .Where(static pair => pair.attribute.Name.ToString() == "RequirePlatformGrant")
            .Where(static pair => pair.attribute.ArgumentList!.Arguments.Any(static argument => argument.Expression is LiteralExpressionSyntax))
            .Select(static pair => pair.file.RelativePath)];

        Assert.Empty(literal);
    }
}
