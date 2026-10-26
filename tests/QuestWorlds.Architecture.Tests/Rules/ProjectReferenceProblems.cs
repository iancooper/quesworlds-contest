using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>
/// The project-reference check shared by the rules that confine a role to the App (R3, R6).
/// A reference to a test project is left to R8, and one to a module with no valid role to R1.
/// </summary>
internal static class ProjectReferenceProblems
{
    /// <summary>Describes each production reference of the module that is not to an App module.</summary>
    public static IEnumerable<string> Find(Solution solution, Module module)
    {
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
