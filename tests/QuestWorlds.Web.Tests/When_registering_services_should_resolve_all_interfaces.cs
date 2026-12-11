using Microsoft.Extensions.DependencyInjection;
using QuestWorlds.Contest;
using QuestWorlds.Randomness;
using QuestWorlds.InMemorySessionStore;
using QuestWorlds.Outcome;
using QuestWorlds.Resolution;
using QuestWorlds.Session;

namespace QuestWorlds.Web.Tests;

public class When_registering_services_should_resolve_all_interfaces
{
    [Fact]
    public void Should_resolve_ISessionCoordinator()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSessionModule();
        services.AddInMemorySessionStore();
        services.AddRandomnessModule();

        // Act
        var provider = services.BuildServiceProvider();
        var coordinator = provider.GetService<ISessionCoordinator>();

        // Assert
        Assert.NotNull(coordinator);
    }

    [Fact]
    public void Should_resolve_IAmARandomSource()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddRandomnessModule();

        // Act
        var provider = services.BuildServiceProvider();
        var source = provider.GetService<IAmARandomSource>();

        // Assert
        Assert.NotNull(source);
    }

    [Fact]
    public void Should_resolve_IAmADiceRoller()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddRandomnessModule();

        // Act
        var provider = services.BuildServiceProvider();
        var roller = provider.GetService<IAmADiceRoller>();

        // Assert
        Assert.NotNull(roller);
    }

    [Fact]
    public void Should_resolve_IContestResolver()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddResolutionModule();

        // Act
        var provider = services.BuildServiceProvider();
        var resolver = provider.GetService<IContestResolver>();

        // Assert
        Assert.NotNull(resolver);
    }

    [Fact]
    public void Should_resolve_IOutcomeInterpreter()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddOutcomeModule();

        // Act
        var provider = services.BuildServiceProvider();
        var interpreter = provider.GetService<IOutcomeInterpreter>();

        // Assert
        Assert.NotNull(interpreter);
    }

    [Fact]
    public void Should_resolve_IAmAContestCoordinator()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSessionModule();
        services.AddInMemorySessionStore();
        services.AddRandomnessModule();
        services.AddResolutionModule();
        services.AddOutcomeModule();
        services.AddContestModule();

        // Act
        var provider = services.BuildServiceProvider();
        var coordinator = provider.GetService<IAmAContestCoordinator>();

        // Assert
        Assert.NotNull(coordinator);
    }
}
