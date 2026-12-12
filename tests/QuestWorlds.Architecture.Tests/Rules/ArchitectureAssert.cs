using Xunit.Sdk;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>Shared assertion for every rule: fails with every violation's message, not a count.</summary>
public static class ArchitectureAssert
{
    /// <summary>Fails, listing each violation with the rule's remedy, unless there are none.</summary>
    public static void NoViolations(ArchitectureRule rule, IReadOnlyCollection<Violation> violations)
    {
        if (violations.Count > 0)
        {
            throw new XunitException(Environment.NewLine + rule.Describe(violations));
        }
    }
}
