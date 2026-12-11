using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_a_new_contest_is_started_after_an_outcome_should_return_the_session_to_framing
{
    private const string PRIZE = "Cross the river";

    private sealed class FixedDiceRoller : IAmADiceRoller
    {
        public DiceRolls Roll() => new(15, 10);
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

    [Fact]
    public async Task Should_return_framing_contest_and_store_it_on_the_session()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("10"));
        await contests.ResolveAsync(session.Id);

        // Act
        var state = await contests.StartNewContestAsync(session.Id);

        // Assert
        Assert.Equal(SessionState.FramingContest, state);
        Assert.Equal(SessionState.FramingContest, (await sessions.GetSessionAsync(session.Id))!.State);
    }

    [Fact]
    public async Task Should_allow_a_new_contest_to_be_framed()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("10"));
        await contests.ResolveAsync(session.Id);
        await contests.StartNewContestAsync(session.Id);

        // Act
        var state = await contests.FrameContestAsync(session.Id, "Climb the wall", new TargetNumber(12));

        // Assert
        Assert.Equal(SessionState.AwaitingPlayerAbility, state);
    }
}
