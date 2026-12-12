using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R6: Driven adapters depend only on the app (ADR-0011 D5, FR5).</summary>
public static class DrivenAdapterDependenciesRule
{
    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R6",
        "Driven adapters depend only on the app",
        "→ Remove the reference: a Driven adapter may reference only App modules. Packages are not restricted.");

    /// <summary>
    /// Finds every Driven-adapter project reference to a non-App project. Packages are not restricted.
    /// A reference to a module with no valid role is left to R1, and one to a test project to R8.
    /// </summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        Rule.Violations(solution.Modules
            .Where(module => module.Role == ModuleRole.DrivenAdapter)
            .SelectMany(module => ProjectReferenceProblems.Find(solution, module)));
}
