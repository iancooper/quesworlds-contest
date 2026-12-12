using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_driven_adapters_should_declare_no_ports
{
    [Fact]
    public void R4_driven_adapters_declare_no_ports()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = DrivenAdapterPortsRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(DrivenAdapterPortsRule.Rule, violations);
    }
}
