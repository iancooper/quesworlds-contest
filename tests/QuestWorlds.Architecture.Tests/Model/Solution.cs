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

    /// <summary>Finds a module by name.</summary>
    public Module Module(string name) => Modules.Single(m => m.Name == name);

    /// <summary>Finds a module by name, or null when no production module has that name.</summary>
    public Module? Find(string name) => Modules.SingleOrDefault(m => m.Name == name);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned)
        {
            owned.Dispose();
        }
    }
}
