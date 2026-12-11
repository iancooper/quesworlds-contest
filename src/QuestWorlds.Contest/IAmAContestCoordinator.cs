using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.Session;

namespace QuestWorlds.Contest;

/// <summary>
/// Driving port that runs a contest from framing to outcome.
/// </summary>
/// <remarks>
/// Each command returns the <see cref="SessionState"/> the session was moved to, so the knowledge of which
/// state follows which action lives only in the coordinator (ADR-0012 D2). Rule failures are reported as
/// <see cref="InvalidOperationException"/> (ADR-0012 D3).
/// </remarks>
public interface IAmAContestCoordinator
{
    /// <summary>
    /// Frames a contest for the session and moves it to awaiting the player's ability.
    /// </summary>
    /// <param name="sessionId">The id of the session.</param>
    /// <param name="prize">The prize at stake.</param>
    /// <param name="resistance">The resistance <see cref="TargetNumber"/> to overcome.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> that cancels the operation. Optional.</param>
    /// <returns>A <see cref="Task{TResult}"/> whose result is the state the session moved to.</returns>
    Task<SessionState> FrameContestAsync(string sessionId, string prize, TargetNumber resistance, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the player's chosen ability for the framed contest.
    /// </summary>
    /// <param name="sessionId">The id of the session.</param>
    /// <param name="abilityName">The name of the ability.</param>
    /// <param name="rating">The ability's <see cref="Rating"/>.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> that cancels the operation. Optional.</param>
    /// <returns>A <see cref="Task{TResult}"/> whose result is the state the session moved to.</returns>
    Task<SessionState> SubmitAbilityAsync(string sessionId, string abilityName, Rating rating, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a modifier to the framed contest. Changes no session state.
    /// </summary>
    /// <param name="sessionId">The id of the session.</param>
    /// <param name="modifier">The <see cref="Modifier"/> to apply.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> that cancels the operation. Optional.</param>
    /// <returns>A <see cref="Task"/> that completes when the modifier has been applied.</returns>
    Task ApplyModifierAsync(string sessionId, Modifier modifier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves the framed contest, rolling the dice and interpreting the outcome.
    /// </summary>
    /// <param name="sessionId">The id of the session.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> that cancels the operation. Optional.</param>
    /// <returns>A <see cref="Task{TResult}"/> whose result is the <see cref="ResolvedContest"/>.</returns>
    Task<ResolvedContest> ResolveAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a new contest by moving the session back to framing.
    /// </summary>
    /// <param name="sessionId">The id of the session.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> that cancels the operation. Optional.</param>
    /// <returns>A <see cref="Task{TResult}"/> whose result is the state the session moved to.</returns>
    Task<SessionState> StartNewContestAsync(string sessionId, CancellationToken cancellationToken = default);
}
