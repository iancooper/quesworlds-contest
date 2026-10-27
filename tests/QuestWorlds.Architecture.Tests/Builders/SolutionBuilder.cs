using Mono.Cecil;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Builders;

/// <summary>
/// Test data builder for fixture models (ADR-0011 D8): hides the noise so a test states only the evident data.
/// </summary>
public sealed class SolutionBuilder
{
    private readonly List<Module> _modules = [];

    /// <summary>
    /// Adds a module; anything not stated is empty, with the plain SDK and its assembly found.
    /// <paramref name="role"/> declares one valid role; <paramref name="declaredRoles"/> states raw values instead.
    /// </summary>
    public SolutionBuilder WithModule(
        string name,
        ModuleRole? role = null,
        string sdk = "Microsoft.NET.Sdk",
        IEnumerable<string>? projectReferences = null, // Include paths, or bare names
        IEnumerable<string>? packageReferences = null,
        IEnumerable<string>? frameworkReferences = null,
        IEnumerable<TypeDefinition>? types = null,
        IEnumerable<string>? declaredRoles = null,
        bool assemblyFound = true)
    {
        _modules.Add(new Module(
            name,
            new RoleDeclaration(declaredRoles?.ToList() ?? (role is null ? [] : [role.Value.ToString()])),
            sdk,
            (projectReferences ?? []).Select(ProjectReference.FromInclude).ToList(),
            (packageReferences ?? []).ToList(),
            (frameworkReferences ?? []).ToList(),
            (types ?? []).ToList(),
            assemblyFound));
        return this;
    }

    /// <summary>Builds the model.</summary>
    public Solution Build() => new(_modules);
}
