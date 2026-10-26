using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R8: nothing references a test project (ADR-0011 D5, FR8).</summary>
public static class TestProjectReferenceRule
{
    private const string RULE = "R8 Nothing references a test project";
    private const string REMEDY = "→ Remove the ProjectReference; production code must never depend on a test project.";

    /// <summary>Finds every production module that references a project under <c>tests/</c> or named like a test project.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        solution.Modules
            .SelectMany(module => module.ProjectReferences
                .Where(reference => reference.IsTestProject)
                .Select(reference => new Violation(RULE, $"{module.Name} references test project {reference.Name}", REMEDY)))
            .Order(Violation.Comparer)
            .ToList();
}
