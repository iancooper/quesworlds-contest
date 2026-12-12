using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_driven_adapters_should_depend_only_on_the_app
{
    [Fact]
    public void R6_driven_adapters_depend_only_on_the_app()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(DrivenAdapterDependenciesRule.Rule, violations);
    }
}
