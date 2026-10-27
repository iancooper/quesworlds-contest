using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_checking_the_solution_every_module_should_declare_exactly_one_role
{
    [Fact]
    public void R1_every_production_module_declares_exactly_one_role()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        ArchitectureAssert.NoViolations(ModuleRoleRule.Rule, violations);
    }
}
