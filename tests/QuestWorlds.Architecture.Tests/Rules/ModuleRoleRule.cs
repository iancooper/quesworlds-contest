using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R1: every production module declares exactly one role, and its assembly is analysed (ADR-0011 D1, D2).</summary>
public static class ModuleRoleRule
{
    private const string ARCHITECTURE_TESTS = "QuestWorlds.Architecture.Tests";

    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R1",
        "Every production module declares exactly one role",
        "→ Add one <QuestWorldsModuleRole> to the project file: App, DrivingAdapter or DrivenAdapter.");

    /// <summary>Finds every module whose role is missing, repeated or unknown, or whose assembly was not found.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        Rule.Violations(solution.Modules.SelectMany(Problems));

    private static IEnumerable<string> Problems(Module module)
    {
        if (!module.AssemblyFound)
        {
            yield return $"{module.Name} has no assembly in the test output; add a ProjectReference to {ARCHITECTURE_TESTS}";
        }

        switch (module.DeclaredRoles)
        {
            case []:
                yield return $"{module.Name} declares no <QuestWorldsModuleRole>";
                break;
            case [var only] when module.Role is null:
                yield return $"{module.Name} declares unknown role '{only}'";
                break;
            case [_, _, ..]:
                yield return $"{module.Name} declares {module.DeclaredRoles.Count} roles ({string.Join(", ", module.DeclaredRoles)})";
                break;
        }
    }
}
