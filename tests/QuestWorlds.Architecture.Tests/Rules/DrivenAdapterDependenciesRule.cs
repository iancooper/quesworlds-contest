using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R6: Driven adapters depend only on the app (ADR-0011 D5, FR5).</summary>
public static class DrivenAdapterDependenciesRule
{
    private const string RULE = "R6 Driven adapters depend only on the app";
    private const string REMEDY = "→ Remove the reference: a Driven adapter may reference only App modules. Packages are not restricted.";

    /// <summary>
    /// Finds every Driven-adapter project reference to a non-App project. Packages are not restricted.
    /// A reference to a module with no valid role is left to R1, and one to a test project to R8.
    /// </summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        solution.Modules
            .Where(module => module.Role == ModuleRole.DrivenAdapter)
            .SelectMany(module => ProjectReferenceProblems.Find(solution, module))
            .Select(problem => new Violation(RULE, problem, REMEDY))
            .Order(Violation.Comparer)
            .ToList();
}
