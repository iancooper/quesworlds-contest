using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_a_contest_cannot_proceed_should_throw_with_the_message_players_see_today
{
    private const string UNKNOWN_SESSION = "NOSUCH";
    private const string NOT_FOUND = "Session 'NOSUCH' not found";
    private const string NOT_FRAMED = "No contest has been framed";
    private const string NOT_READY = "Contest is not ready for resolution - player ability required";

    private sealed class FixedDiceRoller : IAmADiceRoller
    {
        public DiceRolls Roll() => new(5, 15);
    }

    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddSessionModule();
        services.AddSingleton<IAmARandomSource, FixedRandomSource>();
        services.AddInMemorySessionStore();
        services.AddResolutionModule();
        services.AddOutcomeModule();
        services.AddSingleton<IAmADiceRoller, FixedDiceRoller>();
        services.AddContestModule();
        return services.BuildServiceProvider();
    }

    private static async Task AssertRefusedAsync(Func<IAmAContestCoordinator, string, Task> act, bool framed, string sessionId, string expected)
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        if (framed)
            await contests.FrameContestAsync(session.Id, "Cross the river", new TargetNumber(10));
        var id = sessionId == UNKNOWN_SESSION ? UNKNOWN_SESSION : session.Id;

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => act(contests, id));

        // Assert
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public Task Should_refuse_framing_for_an_unknown_session() =>
        AssertRefusedAsync((c, id) => c.FrameContestAsync(id, "Prize", new TargetNumber(10)), false, UNKNOWN_SESSION, NOT_FOUND);

    [Fact]
    public Task Should_refuse_starting_a_new_contest_for_an_unknown_session() =>
        AssertRefusedAsync((c, id) => c.StartNewContestAsync(id), false, UNKNOWN_SESSION, NOT_FOUND);

    [Fact]
    public Task Should_refuse_an_ability_when_no_contest_has_been_framed() =>
        AssertRefusedAsync((c, id) => c.SubmitAbilityAsync(id, "Swim", Rating.Parse("15M")), false, "real", NOT_FRAMED);

    [Fact]
    public Task Should_refuse_a_modifier_when_no_contest_has_been_framed() =>
        AssertRefusedAsync((c, id) => c.ApplyModifierAsync(id, new Modifier(ModifierType.Situational, 10)), false, "real", NOT_FRAMED);

    [Fact]
    public Task Should_refuse_resolution_when_no_contest_has_been_framed() =>
        AssertRefusedAsync((c, id) => c.ResolveAsync(id), false, "real", NOT_FRAMED);

    [Fact]
    public Task Should_refuse_resolution_before_an_ability_is_submitted() =>
        AssertRefusedAsync((c, id) => c.ResolveAsync(id), true, "real", NOT_READY);
}
