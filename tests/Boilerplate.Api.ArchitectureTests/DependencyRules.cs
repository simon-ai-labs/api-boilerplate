namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md section 2: controllers stay thin and depend on interfaces only.</summary>
public sealed class DependencyRules
{
    [Fact]
    public void Controller_constructors_take_interfaces_only()
    {
        string[] violations = [.. RepositorySources.InFolder("Controllers")
            .SelectMany(static file => file.Nodes<ConstructorDeclarationSyntax>().Select(ctor => (file, ctor)))
            .SelectMany(static pair => pair.ctor.ParameterList.Parameters.Select(parameter => (pair.file, parameter)))
            .Where(static pair => !NameOf(pair.parameter.Type!).StartsWith('I'))
            .Select(static pair => $"{pair.file.RelativePath}: {pair.parameter}")];

        Assert.Empty(violations);
    }

    [Fact]
    public void Services_tools_and_controllers_are_resolved_through_interfaces()
    {
        // [FromServices] parameters of MCP tools follow the same rule as constructor parameters.
        string[] violations = [.. RepositorySources.InFolder("Controllers")
            .SelectMany(static file => file.Nodes<ParameterSyntax>().Select(parameter => (file, parameter)))
            .Where(static pair => pair.parameter.AttributeLists.SelectMany(static list => list.Attributes).Any(static attribute => attribute.Name.ToString() == "FromServices"))
            .Where(static pair => !NameOf(pair.parameter.Type!).StartsWith('I'))
            .Select(static pair => $"{pair.file.RelativePath}: {pair.parameter}")];

        Assert.Empty(violations);
    }

    [Fact]
    public void Controllers_never_reference_a_service_implementation()
    {
        HashSet<string> services = [.. RepositorySources.InFolder("Services")
            .SelectMany(static file => file.Nodes<ClassDeclarationSyntax>())
            .Select(static type => type.Identifier.ValueText)];

        string[] violations = [.. RepositorySources.InFolder("Controllers")
            .SelectMany(static file => file.Nodes<IdentifierNameSyntax>().Select(name => (file, name: name.Identifier.ValueText)))
            .Where(pair => services.Contains(pair.name))
            .Select(static pair => $"{pair.file.RelativePath}: {pair.name}")
            .Distinct(StringComparer.Ordinal)];

        Assert.Empty(violations);
    }

    private static string NameOf(TypeSyntax type) => type switch
    {
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
        SimpleNameSyntax simple => simple.Identifier.ValueText,
        NullableTypeSyntax nullable => NameOf(nullable.ElementType),
        _ => type.ToString(),
    };
}
