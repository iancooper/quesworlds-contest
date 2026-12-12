using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_driving_adapters_should_reach_the_app_only_through_driving_ports
{
    [Fact]
    public void R7_driving_adapters_reach_the_app_only_through_driving_ports()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = DrivingAdapterBypassRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(DrivingAdapterBypassRule.Rule, violations);
    }
}
