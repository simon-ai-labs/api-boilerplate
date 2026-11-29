namespace Boilerplate.Api.ArchitectureTests;

/// <summary>One handwritten C# file of the repository, parsed on first use.</summary>
public sealed class SourceFile
{
    /// <summary>The API project, relative to the repository root.</summary>
    public const string ApiProject = "src/Boilerplate.Api/";

    private readonly Lazy<CompilationUnitSyntax> root;

    internal SourceFile(string relativePath, string absolutePath)
    {
        this.RelativePath = relativePath;
        this.FileName = Path.GetFileName(relativePath);
        this.root = new Lazy<CompilationUnitSyntax>(() =>
            (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(File.ReadAllText(absolutePath)).GetRoot());

        if (relativePath.StartsWith(ApiProject, StringComparison.Ordinal))
        {
            string inProject = relativePath[ApiProject.Length..];
            int separator = inProject.IndexOf('/', StringComparison.Ordinal);
            this.IsApi = true;
            this.Folder = separator < 0 ? string.Empty : inProject[..separator];
        }
        else
        {
            this.Folder = string.Empty;
        }
    }

    public string RelativePath { get; }

    public string FileName { get; }

    /// <summary>Whether the file belongs to the API project (production code).</summary>
    public bool IsApi { get; }

    /// <summary>The first folder below the API project, for example <c>Services</c>.</summary>
    public string Folder { get; }

    public bool IsGlobalUsings => string.Equals(this.FileName, "GlobalUsings.cs", StringComparison.Ordinal);

    public CompilationUnitSyntax Root => this.root.Value;

    public IEnumerable<TNode> Nodes<TNode>()
        where TNode : SyntaxNode => this.Root.DescendantNodes().OfType<TNode>();

    public override string ToString() => this.RelativePath;
}
