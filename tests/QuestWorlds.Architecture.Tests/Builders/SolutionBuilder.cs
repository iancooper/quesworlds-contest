using Mono.Cecil;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Builders;

/// <summary>
/// Test data builder for fixture models (ADR-0011 D8): hides the noise so a test states only the evident data.
/// </summary>
public sealed class SolutionBuilder
{
    private const string PLAIN_SDK = "Microsoft.NET.Sdk";

    private readonly List<Module> _modules = [];

    /// <summary>Adds a module that declares one valid role; anything not stated is empty, with the plain SDK and its assembly found.</summary>
    public SolutionBuilder WithModule(
        string name,
        ModuleRole role,
        string sdk = PLAIN_SDK,
        IEnumerable<string>? projectReferences = null, // Include paths, or bare names
        IEnumerable<string>? packageReferences = null,
        IEnumerable<string>? frameworkReferences = null,
        IEnumerable<TypeDefinition>? types = null,
        bool assemblyFound = true) =>
        Add(new Module(
            name,
            new RoleDeclaration([role.ToString()]),
            sdk,
            (projectReferences ?? []).Select(ProjectReference.FromInclude).ToList(),
            (packageReferences ?? []).ToList(),
            (frameworkReferences ?? []).ToList(),
            (types ?? []).ToList(),
            assemblyFound));

    /// <summary>
    /// Adds a module whose role declaration is broken: no value, several, or one that is not a role.
    /// <paramref name="declaredRoles"/> are written as they would appear in the project file; anything else is empty.
    /// </summary>
    public SolutionBuilder WithMisdeclaredModule(string name, params string[] declaredRoles) =>
        Add(new Module(name, new RoleDeclaration(declaredRoles), PLAIN_SDK, [], [], [], [], AssemblyFound: true));

    /// <summary>Builds the model.</summary>
    public Solution Build() => new(_modules);

    private SolutionBuilder Add(Module module)
    {
        _modules.Add(module);
        return this;
    }
}
