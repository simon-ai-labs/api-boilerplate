namespace Boilerplate.Api.ArchitectureTests;

/// <summary>Every handwritten C# file under <c>src/</c> and <c>tests/</c>.</summary>
public static class RepositorySources
{
    private const string SolutionFile = "Boilerplate.slnx";

    private static readonly string[] SourceRoots = ["src", "tests"];

    public static string Root { get; } = LocateRoot();

    public static IReadOnlyList<SourceFile> All { get; } = Load();

    public static IEnumerable<SourceFile> Api => All.Where(static file => file.IsApi);

    public static IEnumerable<SourceFile> InFolder(string folder) =>
        Api.Where(file => string.Equals(file.Folder, folder, StringComparison.Ordinal));

    private static string LocateRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException($"{SolutionFile} not found above {AppContext.BaseDirectory}.");
    }

    private static List<SourceFile> Load() =>
        [.. SourceRoots
            .SelectMany(static folder => Directory.EnumerateFiles(Path.Combine(Root, folder), "*.cs", SearchOption.AllDirectories))
            .Select(static path => Path.GetRelativePath(Root, path).Replace('\\', '/'))
            .Where(static path => !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(static path => new SourceFile(path, Path.Combine(Root, path)))];
}
