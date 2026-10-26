using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// What the architecture rules know about one production module: its project-file declarations and its types.
/// </summary>
/// <param name="Name">The project name, which is also the assembly name.</param>
/// <param name="DeclaredRoles">Every <c>QuestWorldsModuleRole</c> value found in the project file, as written.</param>
/// <param name="Sdk">The project's SDK, such as <c>Microsoft.NET.Sdk</c>.</param>
/// <param name="ProjectReferences">Referenced projects, each with its name and path.</param>
/// <param name="PackageReferences">Names of referenced packages.</param>
/// <param name="FrameworkReferences">Names of referenced shared frameworks.</param>
/// <param name="Types">Every type in the module's assembly, including nested types.</param>
/// <param name="AssemblyFound">Whether the module's assembly was in the test output.</param>
public sealed record Module(
    string Name,
    IReadOnlyList<string> DeclaredRoles,
    string Sdk,
    IReadOnlyList<ProjectReference> ProjectReferences,
    IReadOnlyList<string> PackageReferences,
    IReadOnlyList<string> FrameworkReferences,
    IReadOnlyList<TypeDefinition> Types,
    bool AssemblyFound = true)
{
    /// <summary>The module's role when it declares exactly one valid value; otherwise null.</summary>
    public ModuleRole? Role =>
        DeclaredRoles is [var only] && Enum.TryParse<ModuleRole>(only, out var role) && Enum.IsDefined(role)
            ? role
            : null;
}
