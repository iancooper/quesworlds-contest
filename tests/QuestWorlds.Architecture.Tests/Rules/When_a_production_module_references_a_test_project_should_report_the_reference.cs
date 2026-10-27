using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_a_production_module_references_a_test_project_should_report_the_reference
{
    private const string HEADER = "R8 Nothing references a test project — 1 violation:";
    private const string REMEDY = "→ Remove the ProjectReference; production code must never depend on a test project.";

    [Fact]
    public void Should_report_a_reference_to_a_project_under_tests_naming_both_projects()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Foo",
                ModuleRole.App,
                projectReferences: ["../../tests/Foo.Tests/Foo.Tests.csproj"])
            .Build();

        // Act
        var violations = TestProjectReferenceRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Foo references test project Foo.Tests", violation.ToString());
    }

    [Fact]
    public void Should_report_a_reference_to_a_contract_tests_project_wherever_it_lives()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Foo",
                ModuleRole.App,
                projectReferences: ["../Foo.ContractTests/Foo.ContractTests.csproj"])
            .Build();

        // Act
        var violations = TestProjectReferenceRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Foo references test project Foo.ContractTests", violation.ToString());
    }

    [Fact]
    public void Should_not_report_a_reference_to_another_production_project()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Foo",
                ModuleRole.DrivenAdapter,
                projectReferences: ["../QuestWorlds.Session/QuestWorlds.Session.csproj"])
            .Build();

        // Act
        var violations = TestProjectReferenceRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Foo", ModuleRole.App, projectReferences: ["../../tests/Foo.Tests/Foo.Tests.csproj"])
            .Build();

        // Act
        var message = TestProjectReferenceRule.Rule.Describe(TestProjectReferenceRule.Check(solution));

        // Assert
        Assert.StartsWith(HEADER, message);
        Assert.EndsWith(REMEDY, message);
    }
}
