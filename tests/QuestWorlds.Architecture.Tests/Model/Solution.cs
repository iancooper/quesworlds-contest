using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>The in-memory model of the production modules that the rules run over.</summary>
public sealed class Solution : IDisposable
{
    private readonly IReadOnlyList<IDisposable> _owned;

    /// <summary>Creates a model, taking ownership of resources (such as loaded assemblies) that back it.</summary>
    public Solution(IReadOnlyList<Module> modules, IReadOnlyList<IDisposable>? owned = null)
    {
        Modules = modules;
        _owned = owned ?? [];
    }

    /// <summary>Every production module.</summary>
    public IReadOnlyList<Module> Modules { get; }

    /// <summary>
    /// The public interfaces declared in App modules that some App type implements: the app's driving ports (ADR-0011 D4).
    /// </summary>
    public IReadOnlyList<TypeDefinition> DrivingPorts => AppPorts().Where(port => ImplementedByAnAppType(port)).ToList();

    /// <summary>
    /// The public interfaces declared in App modules that no App type implements: the app's driven ports (ADR-0011 D4).
    /// </summary>
    public IReadOnlyList<TypeDefinition> DrivenPorts => AppPorts().Where(port => !ImplementedByAnAppType(port)).ToList();

    /// <summary>Finds a module by name.</summary>
    public Module Module(string name) => Modules.Single(m => m.Name == name);

    /// <summary>Finds a module by name, or null when no production module has that name.</summary>
    public Module? Find(string name) => Modules.SingleOrDefault(m => m.Name == name);

    private IEnumerable<TypeDefinition> AppPorts() =>
        AppModules().SelectMany(module => module.Types.Where(type => type.IsInterface && (type.IsPublic || type.IsNestedPublic)));

    private bool ImplementedByAnAppType(TypeDefinition port) =>
        AppModules().SelectMany(module => module.Types).Any(type => !type.IsInterface && type.Implements(port));

    private IEnumerable<Module> AppModules() => Modules.Where(module => module.Role == ModuleRole.App);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned)
        {
            owned.Dispose();
        }
    }
}
