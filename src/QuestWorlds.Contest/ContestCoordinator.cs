using QuestWorlds.Framing;
using QuestWorlds.Session;

namespace QuestWorlds.Contest;

/// <summary>
/// Runs a contest from framing to outcome. Framing only so far; the remaining operations follow in later tasks.
/// </summary>
internal sealed class ContestCoordinator : IAmAContestCoordinator
{
    private readonly ISessionCoordinator _sessionCoordinator;
    private readonly IAmAContestFrameStore _frameStore;

    public ContestCoordinator(ISessionCoordinator sessionCoordinator, IAmAContestFrameStore frameStore)
    {
        _sessionCoordinator = sessionCoordinator;
        _frameStore = frameStore;
    }

    /// <inheritdoc />
    public async Task<SessionState> FrameContestAsync(string sessionId, string prize, TargetNumber resistance, CancellationToken cancellationToken = default)
    {
        var frame = new ContestFrame(prize, resistance);
        await _frameStore.SaveFrameAsync(sessionId, frame, cancellationToken);
        await _sessionCoordinator.TransitionSessionStateAsync(sessionId, SessionState.AwaitingPlayerAbility, cancellationToken);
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
    public Task ApplyModifierAsync(string sessionId, Modifier modifier, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public Task<ResolvedContest> ResolveAsync(string sessionId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public Task<SessionState> StartNewContestAsync(string sessionId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
