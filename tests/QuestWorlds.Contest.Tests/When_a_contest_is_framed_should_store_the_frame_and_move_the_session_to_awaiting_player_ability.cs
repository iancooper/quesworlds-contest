using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_a_contest_is_framed_should_store_the_frame_and_move_the_session_to_awaiting_player_ability
{
    private const string PRIZE = "Cross the river";

    private sealed class FixedDiceRoller : IAmADiceRoller
    {
        public DiceRolls Roll() => new(10, 10);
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
    public async Task Should_return_awaiting_player_ability()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");

        // Act
        var state = await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));

        // Assert
        Assert.Equal(SessionState.AwaitingPlayerAbility, state);
    }

    [Fact]
    public async Task Should_store_the_session_in_awaiting_player_ability()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");

        // Act
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));

        // Assert
        var stored = await sessions.GetSessionAsync(session.Id);
        Assert.NotNull(stored);
        Assert.Equal(SessionState.AwaitingPlayerAbility, stored.State);
    }

    [Fact]
    public async Task Should_store_a_frame_with_the_prize_and_resistance()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var frames = container.GetRequiredService<IAmAContestFrameStore>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        var resistance = new TargetNumber(10);

        // Act
        await contests.FrameContestAsync(session.Id, PRIZE, resistance);

        // Assert
        var frame = await frames.GetFrameAsync(session.Id);
        Assert.NotNull(frame);
        Assert.Equal(PRIZE, frame.Prize);
        Assert.Equal(resistance, frame.Resistance);
    }
}
