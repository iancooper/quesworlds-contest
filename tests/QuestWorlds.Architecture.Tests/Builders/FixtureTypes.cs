using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Builders;

/// <summary>Loads fixture types, which are ordinary C# in this test assembly, as Cecil definitions (ADR-0011 D8).</summary>
public static class FixtureTypes
{
    private static readonly Lazy<ModuleDefinition> _module =
        new(() => ModuleDefinition.ReadModule(typeof(FixtureTypes).Assembly.Location));

    /// <summary>Loads <typeparamref name="T"/>, a top-level fixture type, as Cecil sees it in the compiled assembly.</summary>
    public static TypeDefinition Load<T>() => Load(typeof(T));

    /// <summary>Loads <paramref name="fixture"/>, a top-level fixture type, as Cecil sees it in the compiled assembly.</summary>
    public static TypeDefinition Load(Type fixture) => _module.Value.GetType(fixture.FullName!.Replace('+', '/'));
}
