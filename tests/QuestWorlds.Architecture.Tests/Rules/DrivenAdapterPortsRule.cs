using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R4: Driven adapters declare no ports (ADR-0011 D5, FR4). A port belongs to the App module that owns its concept.</summary>
public static class DrivenAdapterPortsRule
{
    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R4",
        "Driven adapters declare no ports",
        "→ Move the interface into the App module that owns the concept it serves; a Driven adapter only implements ports.");

    /// <summary>Finds every public interface, nested ones included, declared in a Driven adapter. Internal interfaces are allowed.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        Rule.Violations(solution.Modules
            .Where(module => module.Role == ModuleRole.DrivenAdapter)
            .SelectMany(module => module.Types
                .Where(type => type.IsInterface && (type.IsPublic || type.IsNestedPublic))
                .Select(type => $"{module.Name} declares public interface {type.FullName.Replace('/', '+')}")));
}
