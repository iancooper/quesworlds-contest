using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_an_ability_is_submitted_should_set_it_on_the_frame_and_move_the_session_to_resolving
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
    public async Task Should_return_resolving_contest()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));

        // Act
        var state = await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("15M"));

        // Assert
        Assert.Equal(SessionState.ResolvingContest, state);
    }

    [Fact]
    public async Task Should_set_the_ability_on_the_stored_frame()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var frames = container.GetRequiredService<IAmAContestFrameStore>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));

        // Act
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("15M"));

        // Assert
        var frame = await frames.GetFrameAsync(session.Id);
        Assert.NotNull(frame);
        Assert.Equal("Swim", frame.PlayerAbilityName);
        Assert.Equal(Rating.Parse("15M"), frame.PlayerRating);
        Assert.True(frame.IsReadyForResolution);
    }
}
