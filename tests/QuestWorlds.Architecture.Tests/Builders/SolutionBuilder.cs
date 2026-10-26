using Mono.Cecil;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Builders;

/// <summary>
/// Test data builder for fixture models (ADR-0011 D8): hides the noise so a test states only the evident data.
/// </summary>
public sealed class SolutionBuilder
{
    private readonly List<Module> _modules = [];

    /// <summary>Adds a module; anything not stated is empty, with the plain SDK.</summary>
    public SolutionBuilder WithModule(
        string name,
        ModuleRole? role = null,
        string sdk = "Microsoft.NET.Sdk",
        IEnumerable<string>? projectReferences = null,
        IEnumerable<string>? packageReferences = null,
        IEnumerable<string>? frameworkReferences = null,
        IEnumerable<TypeDefinition>? types = null)
    {
        _modules.Add(new Module(
            name,
            role,
            sdk,
            (projectReferences ?? []).ToList(),
            (packageReferences ?? []).ToList(),
            (frameworkReferences ?? []).ToList(),
            (types ?? []).ToList()));
        return this;
    }

    /// <summary>Builds the model.</summary>
    public Solution Build() => new(_modules);
}
