using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_a_contest_is_resolved_should_return_the_outcome_of_the_rolled_dice_and_clear_the_frame
{
    private const string PRIZE = "Cross the river";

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

    [Fact]
    public async Task Should_return_the_outcome_of_the_rolled_dice_and_showing_outcome()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("15M"));

        // Act
        var resolved = await contests.ResolveAsync(session.Id);

        // Assert
        Assert.Equal(SessionState.ShowingOutcome, resolved.State);
        Assert.Equal(5, resolved.Outcome.PlayerRoll);
        Assert.Equal(15, resolved.Outcome.ResistanceRoll);
        Assert.Equal(2, resolved.Outcome.PlayerSuccesses);
        Assert.Equal(0, resolved.Outcome.ResistanceSuccesses);
        Assert.Equal(ContestWinner.Player, resolved.Outcome.Winner);
    }

    [Fact]
    public async Task Should_clear_the_frame()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var frames = container.GetRequiredService<IAmAContestFrameStore>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("15M"));

        // Act
        await contests.ResolveAsync(session.Id);

        // Assert
        Assert.Null(await frames.GetFrameAsync(session.Id));
    }
}
