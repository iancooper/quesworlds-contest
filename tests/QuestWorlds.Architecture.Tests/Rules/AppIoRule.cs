using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>R2: the app does no I/O (ADR-0011 D5, D6, FR2). It applies to the app only; adapters exist to do I/O.</summary>
public static class AppIoRule
{
    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R2",
        "The app does no I/O",
        "→ Put this behind a driven port declared in the app, and implement it in a driven adapter.");

    /// <summary>Finds every use, by an App type, of an API on the banned list.</summary>
    public static IReadOnlyList<Violation> Check(Solution solution) =>
        Rule.Violations(solution.Modules
            .Where(module => module.Role == ModuleRole.App)
            .SelectMany(TypeUses.Of)
            .Select(use => (use, category: BannedApis.CategoryOf(use)))
            .Where(found => found.category is not null)
            .Select(found => $"{found.use.Source} uses {found.use.Api} [{found.category}]")
            .Distinct());
}
