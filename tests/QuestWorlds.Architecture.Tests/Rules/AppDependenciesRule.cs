using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R3: the app depends only on the app (ADR-0011 D5, FR3).</summary>
public static class AppDependenciesRule
{
    private const string RULE = "R3 The app depends only on the app";
    private const string REMEDY = "→ Remove the reference: the app may reference only other App modules, allow-listed packages, and no shared framework.";
    private const string PLAIN_SDK = "Microsoft.NET.Sdk";

    /// <summary>
    /// The packages an App module may reference. Widening it is an edit to the architecture tests,
    /// so it shows in review (ADR-0011 Negative).
    /// </summary>
    private static readonly string[] ALLOWED_PACKAGES = ["Microsoft.Extensions.DependencyInjection.Abstractions"];

    /// <summary>
    /// Finds every App-module reference to a non-App project, a package off the allow-list or a shared framework,
    /// and every App module with an SDK other than the plain one. A reference to a module with no valid role is left to R1,
    /// and one to a test project to R8.
    /// </summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        solution.Modules
            .Where(module => module.Role == ModuleRole.App)
            .SelectMany(module => Problems(solution, module))
            .Select(problem => new Violation(RULE, problem, REMEDY))
            .Order(Violation.Comparer)
            .ToList();

    private static IEnumerable<string> Problems(Solution solution, Module module)
    {
        if (module.Sdk != PLAIN_SDK)
        {
            yield return $"{module.Name} uses SDK {module.Sdk}, not {PLAIN_SDK}";
        }

        foreach (var framework in module.FrameworkReferences)
        {
            yield return $"{module.Name} references framework {framework}";
        }

        foreach (var package in module.PackageReferences.Except(ALLOWED_PACKAGES))
        {
            yield return $"{module.Name} references package {package}, which is not on the allow-list";
        }

        foreach (var reference in module.ProjectReferences.Where(reference => !reference.IsTestProject))
        {
            var target = solution.Modules.SingleOrDefault(candidate => candidate.Name == reference.Name);
            if (target is null)
            {
                yield return $"{module.Name} references {reference.Name}, which is not a production module";
            }
            else if (target.Role is { } role && role != ModuleRole.App)
            {
                yield return $"{module.Name} references {reference.Name}, a {role} module";
            }
        }
    }
}
