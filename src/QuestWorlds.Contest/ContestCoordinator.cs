using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest;

/// <summary>
/// Runs a contest from framing to outcome. Framing only so far; the remaining operations follow in later tasks.
/// </summary>
internal sealed class ContestCoordinator : IAmAContestCoordinator
{
    private readonly ISessionCoordinator _sessionCoordinator;
    private readonly IAmAContestFrameStore _frameStore;
    private readonly IAmADiceRoller _diceRoller;
    private readonly IContestResolver _contestResolver;
    private readonly IOutcomeInterpreter _outcomeInterpreter;

    public ContestCoordinator(
        ISessionCoordinator sessionCoordinator,
        IAmAContestFrameStore frameStore,
        IAmADiceRoller diceRoller,
        IContestResolver contestResolver,
        IOutcomeInterpreter outcomeInterpreter)
    {
        _sessionCoordinator = sessionCoordinator;
        _frameStore = frameStore;
        _diceRoller = diceRoller;
        _contestResolver = contestResolver;
        _outcomeInterpreter = outcomeInterpreter;
    }

    /// <inheritdoc />
    public async Task<SessionState> FrameContestAsync(string sessionId, string prize, TargetNumber resistance, CancellationToken cancellationToken = default)
    {
        var frame = new ContestFrame(prize, resistance);
        // Transition first so an unknown session is refused before any frame is stored for it.
        await _sessionCoordinator.TransitionSessionStateAsync(sessionId, SessionState.AwaitingPlayerAbility, cancellationToken);
        await _frameStore.SaveFrameAsync(sessionId, frame, cancellationToken);
        return SessionState.AwaitingPlayerAbility;
    }

    /// <inheritdoc />
    public async Task<SessionState> SubmitAbilityAsync(string sessionId, string abilityName, Rating rating, CancellationToken cancellationToken = default)
    {
        var frame = await _frameStore.GetFrameAsync(sessionId, cancellationToken)
            ?? throw new InvalidOperationException("No contest has been framed");
        frame.SetPlayerAbility(abilityName, rating);
        await _frameStore.SaveFrameAsync(sessionId, frame, cancellationToken);
        await _sessionCoordinator.TransitionSessionStateAsync(sessionId, SessionState.ResolvingContest, cancellationToken);
        return SessionState.ResolvingContest;
    }

    /// <inheritdoc />
    public async Task ApplyModifierAsync(string sessionId, Modifier modifier, CancellationToken cancellationToken = default)
    {
        var frame = await _frameStore.GetFrameAsync(sessionId, cancellationToken)
            ?? throw new InvalidOperationException("No contest has been framed");
        frame.ApplyModifier(modifier);
        await _frameStore.SaveFrameAsync(sessionId, frame, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ResolvedContest> ResolveAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var frame = await _frameStore.GetFrameAsync(sessionId, cancellationToken)
            ?? throw new InvalidOperationException("No contest has been framed");
        if (!frame.IsReadyForResolution)
            throw new InvalidOperationException("Contest is not ready for resolution - player ability required");
        var rolls = _diceRoller.Roll();
        var result = _contestResolver.Resolve(frame, rolls);
        var outcome = _outcomeInterpreter.Interpret(result, frame);
        await _sessionCoordinator.TransitionSessionStateAsync(sessionId, SessionState.ShowingOutcome, cancellationToken);
        await _frameStore.ClearFrameAsync(sessionId, cancellationToken);
        return new ResolvedContest(outcome, SessionState.ShowingOutcome);
    }

    /// <inheritdoc />
    public async Task<SessionState> StartNewContestAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await _sessionCoordinator.TransitionSessionStateAsync(sessionId, SessionState.FramingContest, cancellationToken);
        return SessionState.FramingContest;
    }
}
