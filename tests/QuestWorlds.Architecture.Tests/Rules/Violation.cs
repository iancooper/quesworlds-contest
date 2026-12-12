namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>One breach of an architecture rule; formats itself as a single line (ADR-0011 D7).</summary>
/// <param name="Description">The offender and what is wrong with it.</param>
public sealed record Violation(string Description)
{
    /// <inheritdoc />
    public override string ToString() => Description;
}
