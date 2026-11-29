namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md section 11: GlobalUsings.cs is the only place a namespace is imported.</summary>
public sealed class UsingDirectiveRules
{
    [Fact]
    public void No_file_outside_GlobalUsings_has_a_using_directive()
    {
        string[] violations = [.. RepositorySources.All
            .Where(static file => !file.IsGlobalUsings && file.Root.Usings.Count > 0)
            .Select(static file => file.RelativePath)];

        Assert.Empty(violations);
    }

    [Fact]
    public void GlobalUsings_contains_nothing_but_global_usings()
    {
        string[] violations = [.. RepositorySources.All
            .Where(static file => file.IsGlobalUsings)
            .Where(static file => file.Root.Members.Count > 0 || file.Root.Usings.Any(static directive => directive.GlobalKeyword.IsKind(SyntaxKind.None)))
            .Select(static file => file.RelativePath)];

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_file_uses_a_file_scoped_namespace_matching_its_project()
    {
        string[] violations = [.. RepositorySources.Api
            .Where(static file => !file.IsGlobalUsings)
            .Where(static file => file.Root.Members.OfType<FileScopedNamespaceDeclarationSyntax>().SingleOrDefault() is not { } ns
                || !ns.Name.ToString().StartsWith("Boilerplate.Api", StringComparison.Ordinal))
            .Select(static file => file.RelativePath)];

        Assert.Empty(violations);
    }
}
