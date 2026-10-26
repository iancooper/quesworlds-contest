using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// What the architecture rules know about one production module: its project-file declarations and its types.
/// </summary>
/// <param name="Name">The project name, which is also the assembly name.</param>
/// <param name="Role">The declared role, or null when the project file does not declare a valid one.</param>
/// <param name="Sdk">The project's SDK, such as <c>Microsoft.NET.Sdk</c>.</param>
/// <param name="ProjectReferences">Names of referenced projects.</param>
/// <param name="PackageReferences">Names of referenced packages.</param>
/// <param name="FrameworkReferences">Names of referenced shared frameworks.</param>
/// <param name="Types">Every type in the module's assembly, including nested types.</param>
public sealed record Module(
    string Name,
    ModuleRole? Role,
    string Sdk,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<string> PackageReferences,
    IReadOnlyList<string> FrameworkReferences,
    IReadOnlyList<TypeDefinition> Types);
