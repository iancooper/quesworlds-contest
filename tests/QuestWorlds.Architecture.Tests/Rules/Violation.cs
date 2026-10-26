namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>One breach of an architecture rule; formats itself as a single line (ADR-0011 D7).</summary>
/// <param name="Rule">The rule's id and name, such as "R1 Every production module declares exactly one role".</param>
/// <param name="Description">The offender and what is wrong with it.</param>
/// <param name="Remedy">The rule's one-line remedy.</param>
public sealed record Violation(string Rule, string Description, string Remedy)
{
    /// <summary>Formats violations of one rule, sorted, as a header, one line each, and the remedy.</summary>
    public static string Describe(IReadOnlyCollection<Violation> violations)
    {
        if (violations.Count == 0)
        {
            return string.Empty;
        }

        var first = violations.First();
        var noun = violations.Count == 1 ? "violation" : "violations";
        var lines = violations.Order(Comparer).Select(v => $"  {v}");
        return string.Join(
            Environment.NewLine,
            [$"{first.Rule} — {violations.Count} {noun}:", .. lines, $"  {first.Remedy}"]);
    }

    /// <summary>Orders violations by description so output is deterministic.</summary>
    public static IComparer<Violation> Comparer { get; } =
        Comparer<Violation>.Create((a, b) => string.CompareOrdinal(a.Description, b.Description));

    /// <inheritdoc />
    public override string ToString() => Description;
}
