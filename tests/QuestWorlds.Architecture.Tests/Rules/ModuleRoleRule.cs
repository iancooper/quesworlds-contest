using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R1: every production module declares exactly one role, and its assembly is analysed (ADR-0011 D1, D2).</summary>
public static class ModuleRoleRule
{
    private const string RULE = "R1 Every production module declares exactly one role";
    private const string REMEDY = "→ Add one <QuestWorldsModuleRole> to the project file: App, DrivingAdapter or DrivenAdapter.";
    private const string ARCHITECTURE_TESTS = "QuestWorlds.Architecture.Tests";

    /// <summary>Finds every module whose role is missing, repeated or unknown, or whose assembly was not found.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        solution.Modules
            .SelectMany(Problems)
            .Select(problem => new Violation(RULE, problem, REMEDY))
            .Order(Violation.Comparer)
            .ToList();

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
