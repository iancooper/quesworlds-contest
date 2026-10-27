using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_no_production_module_should_reference_a_test_project
{
    [Fact]
    public void R8_nothing_references_a_test_project()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = TestProjectReferenceRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(TestProjectReferenceRule.Rule, violations);
    }
}
