using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_a_module_has_no_single_valid_role_should_report_it_by_name
{
    private const string HEADER = "R1 Every production module declares exactly one role — 1 violation:";
    private const string REMEDY = "→ Add one <QuestWorldsModuleRole> to the project file: App, DrivingAdapter or DrivenAdapter.";

    [Fact]
    public void Should_report_a_module_with_no_role()
    {
        // Arrange
        var solution = new SolutionBuilder().WithMisdeclaredModule("QuestWorlds.Roleless").Build();

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Roleless declares no <QuestWorldsModuleRole>", violation.ToString());
    }

    [Fact]
    public void Should_report_a_module_with_two_roles()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithMisdeclaredModule("QuestWorlds.Twofaced", "App", "DrivenAdapter")
            .Build();

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Twofaced declares 2 roles (App, DrivenAdapter)", violation.ToString());
    }

    [Fact]
    public void Should_report_a_module_with_an_unknown_role()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithMisdeclaredModule("QuestWorlds.Strange", "Adapter")
            .Build();

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Strange declares unknown role 'Adapter'", violation.ToString());
    }

    [Fact]
    public void Should_tell_the_author_to_reference_a_module_whose_assembly_is_missing()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Unreferenced", ModuleRole.App, assemblyFound: false)
            .Build();

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains(
            "QuestWorlds.Unreferenced has no assembly in the test output; add a ProjectReference to QuestWorlds.Architecture.Tests",
            violation.ToString());
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder().WithMisdeclaredModule("QuestWorlds.Roleless").Build();

        // Act
        var message = ModuleRoleRule.Rule.Describe(ModuleRoleRule.Check(solution));

        // Assert
        Assert.StartsWith(HEADER, message);
        Assert.EndsWith(REMEDY, message);
    }

    [Fact]
    public void Should_list_violations_sorted_by_module_name()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithMisdeclaredModule("QuestWorlds.Zulu")
            .WithMisdeclaredModule("QuestWorlds.Alpha")
            .Build();

        // Act
        var violations = ModuleRoleRule.Check(solution);

        // Assert
        Assert.Collection(
            violations,
            v => Assert.Contains("QuestWorlds.Alpha", v.ToString()),
            v => Assert.Contains("QuestWorlds.Zulu", v.ToString()));
    }
}
