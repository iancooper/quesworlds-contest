using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.AppPorts;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_a_driven_adapter_implements_no_driven_port_or_a_driven_port_has_no_adapter_should_report_it
{
    private const string FIXTURES = "QuestWorlds.Architecture.Tests.Fixtures.AppPorts.";

    [Fact]
    public void Should_classify_an_app_interface_an_app_type_implements_as_a_driving_port_and_the_rest_as_driven()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Resolution",
                ModuleRole.App,
                types:
                [
                    FixtureTypes.Load<IAmADrivingPort>(),
                    FixtureTypes.Load<IAmADrivenPort>(),
                    FixtureTypes.Load<IAmAnInternalInterface>(),
                    FixtureTypes.Load<AppServiceImplementingADrivingPort>(),
                ])
            .Build();

        // Act
        var drivingPorts = solution.DrivingPorts.Select(port => port.FullName);
        var drivenPorts = solution.DrivenPorts.Select(port => port.FullName);

        // Assert
        Assert.Equal([FIXTURES + "IAmADrivingPort"], drivingPorts);
        Assert.Equal([FIXTURES + "IAmADrivenPort"], drivenPorts);
    }

    [Fact]
    public void Should_not_report_adapters_that_implement_every_driven_port()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Resolution", ModuleRole.App, types: [FixtureTypes.Load<IAmADrivenPort>(), FixtureTypes.Load<IAmAnotherDrivenPort>()])
            .WithModule("QuestWorlds.DiceRoller", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingBothDrivenPorts>()])
            .Build();

        // Act
        var violations = DrivenAdapterImplementsPortsRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_report_a_driven_adapter_that_implements_nothing_from_the_app()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Resolution", ModuleRole.App, types: [FixtureTypes.Load<IAmADrivenPort>()])
            .WithModule("QuestWorlds.DiceRoller", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingNothing>()])
            .WithModule("QuestWorlds.Dice", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingADrivenPort>()])
            .Build();

        // Act
        var violations = DrivenAdapterImplementsPortsRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal("QuestWorlds.DiceRoller implements no driven port", violation.ToString());
    }

    [Fact]
    public void Should_report_a_driven_adapter_that_implements_only_a_driving_port()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Resolution",
                ModuleRole.App,
                types: [FixtureTypes.Load<IAmADrivingPort>(), FixtureTypes.Load<AppServiceImplementingADrivingPort>()])
            .WithModule("QuestWorlds.DiceRoller", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingADrivingPort>()])
            .Build();

        // Act
        var violations = DrivenAdapterImplementsPortsRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal("QuestWorlds.DiceRoller implements no driven port", violation.ToString());
    }

    [Fact]
    public void Should_report_a_driven_port_that_no_driven_adapter_implements()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Resolution", ModuleRole.App, types: [FixtureTypes.Load<IAmADrivenPort>(), FixtureTypes.Load<IAmAnotherDrivenPort>()])
            .WithModule("QuestWorlds.DiceRoller", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingADrivenPort>()])
            .Build();

        // Act
        var violations = DrivenAdapterImplementsPortsRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal(FIXTURES + "IAmAnotherDrivenPort has no implementation in any Driven adapter", violation.ToString());
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Resolution", ModuleRole.App, types: [FixtureTypes.Load<IAmADrivenPort>()])
            .WithModule("QuestWorlds.DiceRoller", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<AdapterImplementingNothing>()])
            .Build();

        // Act
        var message = DrivenAdapterImplementsPortsRule.Rule.Describe(DrivenAdapterImplementsPortsRule.Check(solution));

        // Assert
        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "R5 Driven adapters implement the app's driven ports, and every driven port has one — 2 violations:",
                "  " + FIXTURES + "IAmADrivenPort has no implementation in any Driven adapter",
                "  QuestWorlds.DiceRoller implements no driven port",
                "  → Make each Driven adapter implement a driven port declared in an App module, and give each driven port a Driven adapter that implements it."),
            message);
    }
}
