using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.DrivenAdapterPorts;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_a_driven_adapter_declares_a_public_interface_should_report_the_interface
{
    private const string FIXTURES = "QuestWorlds.Architecture.Tests.Fixtures.DrivenAdapterPorts.";

    [Fact]
    public void Should_report_a_public_interface_in_a_driven_adapter_by_name()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Randomness", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<IAmAPortDeclaredByAnAdapter>()])
            .Build();

        // Act
        var violations = DrivenAdapterPortsRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal(
            "QuestWorlds.Randomness declares public interface " + FIXTURES + "IAmAPortDeclaredByAnAdapter",
            violation.ToString());
    }

    [Fact]
    public void Should_not_report_an_internal_interface_in_a_driven_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Randomness", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<IAmAnInternalAdapterDetail>()])
            .Build();

        // Act
        var violations = DrivenAdapterPortsRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_report_a_public_interface_in_a_driving_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Web", ModuleRole.DrivingAdapter, types: [FixtureTypes.Load<IAmADrivingAdapterClient>()])
            .Build();

        // Act
        var violations = DrivenAdapterPortsRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Randomness", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load<IAmAPortDeclaredByAnAdapter>()])
            .Build();

        // Act
        var message = DrivenAdapterPortsRule.Rule.Describe(DrivenAdapterPortsRule.Check(solution));

        // Assert
        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "R4 Driven adapters declare no ports — 1 violation:",
                "  QuestWorlds.Randomness declares public interface " + FIXTURES + "IAmAPortDeclaredByAnAdapter",
                "  → Move the interface into the App module that owns the concept it serves; a Driven adapter only implements ports."),
            message);
    }
}
