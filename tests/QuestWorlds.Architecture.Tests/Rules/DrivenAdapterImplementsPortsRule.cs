using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R5: Driven adapters implement the app's driven ports, and every driven port has an adapter (ADR-0011 D5, FR5, AC9).</summary>
public static class DrivenAdapterImplementsPortsRule
{
    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R5",
        "Driven adapters implement the app's driven ports, and every driven port has one",
        "→ Make each Driven adapter implement a driven port declared in an App module, and give each driven port a Driven adapter that implements it.");

    /// <summary>Finds each Driven adapter that implements no driven port, and each driven port no Driven adapter implements.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution)
    {
        var drivenPorts = solution.DrivenPorts;
        var adapters = solution.Modules.Where(module => module.Role == ModuleRole.DrivenAdapter).ToList();
        var problems = new List<string>();

        problems.AddRange(adapters
            .Where(adapter => !adapter.Types.Any(type => drivenPorts.Any(type.Implements)))
            .Select(adapter => $"{adapter.Name} implements no driven port"));

        problems.AddRange(drivenPorts
            .Where(port => !adapters.Any(adapter => adapter.Types.Any(type => type.Implements(port))))
            .Select(port => $"{port.FullName.Replace('/', '+')} has no implementation in any Driven adapter"));

        return Rule.Violations(problems);
    }
}
