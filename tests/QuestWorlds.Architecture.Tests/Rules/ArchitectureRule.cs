namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>
/// An architecture rule's identity and remedy: turns the problems a rule finds into sorted violations,
/// and describes them (ADR-0011 D7).
/// </summary>
/// <param name="Id">The rule's id, such as "R1".</param>
/// <param name="Name">The rule's name, such as "Every production module declares exactly one role".</param>
/// <param name="Remedy">The rule's one-line remedy.</param>
public sealed record ArchitectureRule(string Id, string Name, string Remedy)
{
    /// <summary>Turns each problem into a violation, sorted by description so output is deterministic.</summary>
    public IReadOnlyList<Violation> Violations(IEnumerable<string> problems) =>
        problems
            .Order(StringComparer.Ordinal)
            .Select(problem => new Violation(problem))
            .ToList();

    /// <summary>Formats this rule's violations as a header, one line each, and the remedy.</summary>
    public string Describe(IReadOnlyCollection<Violation> violations)
    {
        if (violations.Count == 0)
        {
            return string.Empty;
        }

        var noun = violations.Count == 1 ? "violation" : "violations";
        return string.Join(
            Environment.NewLine,
            [$"{Id} {Name} — {violations.Count} {noun}:", .. violations.Select(v => $"  {v}"), $"  {Remedy}"]);
    }
}
