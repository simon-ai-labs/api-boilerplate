namespace Boilerplate.Api.ArchitectureTests;

/// <summary>AGENTS.md section 1: the folders of the API and one type per file.</summary>
public sealed class LayoutRules
{
    private static readonly string[] AllowedFolders =
        [string.Empty, "Configuration", "Controllers", "Domain", "Dtos", "Interfaces", "Middleware", "Services"];

    [Fact]
    public void The_sources_are_found()
    {
        Assert.Contains(RepositorySources.Api, static file => file.FileName == "Program.cs");
    }

    [Fact]
    public void Production_code_lives_only_in_the_agreed_folders()
    {
        string[] misplaced = [.. RepositorySources.Api
            .Where(static file => !AllowedFolders.Contains(file.Folder, StringComparer.Ordinal))
            .Select(static file => file.RelativePath)];

        Assert.Empty(misplaced);
    }

    [Fact]
    public void Every_production_file_declares_exactly_one_type_named_like_the_file()
    {
        string[] violations = [.. RepositorySources.Api
            .Where(static file => !file.IsGlobalUsings)
            .Where(static file =>
            {
                string[] types = [.. file.Nodes<BaseTypeDeclarationSyntax>().Select(static type => type.Identifier.ValueText)
                    .Concat(file.Nodes<DelegateDeclarationSyntax>().Select(static type => type.Identifier.ValueText))];
                return types.Length != 1 || types[0] + ".cs" != file.FileName;
            })
            .Select(static file => file.RelativePath)];

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_interface_lives_in_Interfaces_and_every_service_in_Services()
    {
        string[] violations = [.. RepositorySources.Api
            .SelectMany(static file => file.Nodes<BaseTypeDeclarationSyntax>().Select(type => (file, type)))
            .Where(static pair =>
                (pair.type is InterfaceDeclarationSyntax && pair.file.Folder != "Interfaces")
                || (pair.type.Identifier.ValueText.EndsWith("Service", StringComparison.Ordinal) && pair.type is ClassDeclarationSyntax && pair.file.Folder != "Services"))
            .Select(static pair => pair.file.RelativePath)];

        Assert.Empty(violations);
    }
}
