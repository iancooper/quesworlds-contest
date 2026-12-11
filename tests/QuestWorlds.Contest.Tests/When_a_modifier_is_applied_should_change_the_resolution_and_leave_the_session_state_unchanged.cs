using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Framing;
using QuestWorlds.Outcome;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

public class When_a_modifier_is_applied_should_change_the_resolution_and_leave_the_session_state_unchanged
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
    public async Task Should_leave_the_session_state_unchanged()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var session = await sessions.CreateSessionAsync("GM Name", "gm-connection");
        await contests.FrameContestAsync(session.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(session.Id, "Swim", Rating.Parse("10"));
        var before = (await sessions.GetSessionAsync(session.Id))!.State;

        // Act
        await contests.ApplyModifierAsync(session.Id, new Modifier(ModifierType.Situational, 10));

        // Assert
        var after = (await sessions.GetSessionAsync(session.Id))!.State;
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Should_change_the_resolution()
    {
        // Arrange
        using var container = BuildContainer();
        var sessions = container.GetRequiredService<ISessionCoordinator>();
        var contests = container.GetRequiredService<IAmAContestCoordinator>();
        var unmodified = await sessions.CreateSessionAsync("GM Name", "gm-connection-1");
        await contests.FrameContestAsync(unmodified.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(unmodified.Id, "Swim", Rating.Parse("10"));
        var modified = await sessions.CreateSessionAsync("GM Name", "gm-connection-2");
        await contests.FrameContestAsync(modified.Id, PRIZE, new TargetNumber(10));
        await contests.SubmitAbilityAsync(modified.Id, "Swim", Rating.Parse("10"));

        // Act
        await contests.ApplyModifierAsync(modified.Id, new Modifier(ModifierType.Situational, 10));
        var withoutModifier = await contests.ResolveAsync(unmodified.Id);
        var withModifier = await contests.ResolveAsync(modified.Id);

        // Assert
        Assert.Equal(0, withoutModifier.Outcome.PlayerSuccesses);
        Assert.Equal(1, withModifier.Outcome.PlayerSuccesses);
    }
}
