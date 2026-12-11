using Microsoft.AspNetCore.SignalR;

using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Session;

namespace QuestWorlds.Web.Hubs;

/// <summary>
/// SignalR hub for real-time contest coordination between GM and players.
/// Handles session management, contest framing, ability submission, and resolution.
/// </summary>
public class ContestHub : Hub<IContestHubClient>
{
    private readonly ISessionCoordinator _sessionCoordinator;
    private readonly IAmAContestCoordinator _contestCoordinator;

    /// <summary>
    /// Creates a new instance of the ContestHub with the required driving ports.
    /// </summary>
    /// <param name="sessionCoordinator">The session coordinator for managing sessions.</param>
    /// <param name="contestCoordinator">The contest coordinator that runs a contest from framing to outcome.</param>
    public ContestHub(
        ISessionCoordinator sessionCoordinator,
        IAmAContestCoordinator contestCoordinator)
    {
        _sessionCoordinator = sessionCoordinator;
        _contestCoordinator = contestCoordinator;
    }

    /// <summary>
    /// Creates a new session with the caller as the GM.
    /// </summary>
    /// <param name="gmName">The name of the Game Master.</param>
    /// <returns>The unique session ID that players can use to join.</returns>
    public async Task<string> CreateSession(string gmName)
    {
        var session = await _sessionCoordinator.CreateSessionAsync(gmName, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, session.Id);
        await Clients.Caller.SessionCreated(session.Id);
        return session.Id;
    }

    /// <summary>
    /// Joins an existing session as a player.
    /// </summary>
    /// <param name="sessionId">The session ID to join.</param>
    /// <param name="playerName">The name of the player joining.</param>
    public async Task JoinSession(string sessionId, string playerName)
    {
        try
        {
            await _sessionCoordinator.JoinSessionAsync(sessionId, playerName, Context.ConnectionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
            await Clients.Group(sessionId).PlayerJoined(playerName);
        }
        catch (InvalidOperationException ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }

    /// <summary>
    /// Frames a new contest with the specified prize and resistance.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="prize">The prize at stake in the contest.</param>
    /// <param name="resistanceTn">The resistance target number in QuestWorlds notation.</param>
    public async Task FrameContest(string sessionId, string prize, string resistanceTn)
    {
        try
        {
            //TODO: We could possibly move Rating.Parse within TargetNumber.FromRating to hide details
            var resistance = TargetNumber.FromRating(Rating.Parse(resistanceTn));
            var state = await _contestCoordinator.FrameContestAsync(sessionId, prize, resistance);

            await Clients.Group(sessionId).ContestFramed(prize, resistanceTn);
            await Clients.Group(sessionId).SessionStateChanged(state);
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }

    /// <summary>
    /// Submits the player's ability for the current contest.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="abilityName">The name of the ability being used.</param>
    /// <param name="rating">The ability rating in QuestWorlds notation.</param>
    public async Task SubmitAbility(string sessionId, string abilityName, string rating)
    {
        try
        {
            var state = await _contestCoordinator.SubmitAbilityAsync(sessionId, abilityName, Rating.Parse(rating));

            await Clients.Group(sessionId).AbilitySubmitted(abilityName, rating);
            await Clients.Group(sessionId).SessionStateChanged(state);
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }

    /// <summary>
    /// Applies a modifier to the current contest.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="type">The modifier type (Stretch, Situational, Augment, Hindrance, or BenefitConsequence).</param>
    /// <param name="value">The modifier value (must be ±5 or ±10).</param>
    public async Task ApplyModifier(string sessionId, string type, int value)
    {
        try
        {
            if (!Enum.TryParse<ModifierType>(type, true, out var modifierType))
            {
                await Clients.Caller.Error($"Invalid modifier type: {type}");
                return;
            }

            await _contestCoordinator.ApplyModifierAsync(sessionId, new Modifier(modifierType, value));

            await Clients.Group(sessionId).ModifierApplied(type, value);
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }

    /// <summary>
    /// Resolves the current contest by rolling dice and determining the outcome.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    public async Task ResolveContest(string sessionId)
    {
        try
        {
            var resolved = await _contestCoordinator.ResolveAsync(sessionId);

            await Clients.Group(sessionId).ContestResolved(resolved.Outcome);
            await Clients.Group(sessionId).SessionStateChanged(resolved.State);
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }

    /// <summary>
    /// Starts a new contest in the session, transitioning to the framing state.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    public async Task StartNewContest(string sessionId)
    {
        try
        {
            var state = await _contestCoordinator.StartNewContestAsync(sessionId);

            await Clients.Group(sessionId).SessionStateChanged(state);
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }
}
