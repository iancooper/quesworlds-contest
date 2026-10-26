namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>A <c>ProjectReference</c> from a project file: the referenced project's name and where it points.</summary>
/// <param name="Name">The referenced project's name, without directory or extension.</param>
/// <param name="Path">The <c>Include</c> path as written, with forward slashes, such as <c>../../tests/Foo.Tests/Foo.Tests.csproj</c>.</param>
public sealed record ProjectReference(string Name, string Path)
{
    private static readonly string[] TEST_PROJECT_SUFFIXES = [".Tests", ".ContractTests"];
    private const string TESTS_DIRECTORY = "tests";

    /// <summary>Creates a reference from an <c>Include</c> path, in either slash style.</summary>
    public static ProjectReference FromInclude(string include)
    {
        var path = include.Replace('\\', '/');
        return new ProjectReference(System.IO.Path.GetFileNameWithoutExtension(path), path);
    }

    /// <summary>Whether the reference points at a test project: one under <c>tests/</c>, or named <c>.Tests</c> or <c>.ContractTests</c> (ADR-0011 D2).</summary>
    public bool IsTestProject =>
        Path.Split('/').SkipLast(1).Contains(TESTS_DIRECTORY, StringComparer.OrdinalIgnoreCase)
        || TEST_PROJECT_SUFFIXES.Any(suffix => Name.EndsWith(suffix, StringComparison.Ordinal));
}
