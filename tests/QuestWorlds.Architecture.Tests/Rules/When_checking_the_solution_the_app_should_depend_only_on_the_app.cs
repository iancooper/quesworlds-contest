using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_the_app_should_depend_only_on_the_app
{
    [Fact]
    public void R3_the_app_depends_only_on_the_app()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(AppDependenciesRule.Rule, violations);
    }
}
