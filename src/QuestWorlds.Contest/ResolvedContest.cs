using QuestWorlds.Outcome;
using QuestWorlds.Session;

namespace QuestWorlds.Contest;

/// <summary>
/// The result of resolving a contest: the outcome to show and the state the session moved to.
/// </summary>
/// <param name="Outcome">The <see cref="ContestOutcome"/> of the contest.</param>
/// <param name="State">The <see cref="SessionState"/> the session moved to.</param>
public sealed record ResolvedContest(ContestOutcome Outcome, SessionState State);
