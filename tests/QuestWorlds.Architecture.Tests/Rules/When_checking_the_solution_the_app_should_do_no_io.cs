using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_the_app_should_do_no_io
{
    [Fact]
    public void R2_the_app_does_no_io()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = AppIoRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(AppIoRule.Rule, violations);
    }
}
