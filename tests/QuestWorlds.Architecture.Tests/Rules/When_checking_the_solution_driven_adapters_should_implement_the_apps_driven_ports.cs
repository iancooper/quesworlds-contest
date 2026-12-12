using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_driven_adapters_should_implement_the_apps_driven_ports
{
    [Fact]
    public void R5_driven_adapters_implement_the_apps_driven_ports()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = DrivenAdapterImplementsPortsRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(DrivenAdapterImplementsPortsRule.Rule, violations);
    }
}
