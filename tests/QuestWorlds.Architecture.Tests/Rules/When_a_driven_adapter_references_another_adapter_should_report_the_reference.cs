using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_a_driven_adapter_references_another_adapter_should_report_the_reference
{
    private const string HEADER = "R6 Driven adapters depend only on the app — 1 violation:";
    private const string REMEDY = "→ Remove the reference: a Driven adapter may reference only App modules. Packages are not restricted.";

    [Fact]
    public void Should_report_a_project_reference_to_another_driven_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, projectReferences: ["../QuestWorlds.Memory/QuestWorlds.Memory.csproj"])
            .WithModule("QuestWorlds.Memory", ModuleRole.DrivenAdapter)
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Sqlite references QuestWorlds.Memory, a DrivenAdapter module", violation.ToString());
    }

    [Fact]
    public void Should_report_a_project_reference_to_a_driving_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, projectReferences: ["../QuestWorlds.Web/QuestWorlds.Web.csproj"])
            .WithModule("QuestWorlds.Web", ModuleRole.DrivingAdapter)
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Sqlite references QuestWorlds.Web, a DrivingAdapter module", violation.ToString());
    }

    [Fact]
    public void Should_report_a_project_reference_to_a_project_that_is_not_in_the_solution()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, projectReferences: ["../Elsewhere/Elsewhere.csproj"])
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Sqlite references Elsewhere, which is not a production module", violation.ToString());
    }

    [Fact]
    public void Should_leave_a_reference_to_a_module_without_a_valid_role_to_the_role_rule()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, projectReferences: ["../QuestWorlds.Odd/QuestWorlds.Odd.csproj"])
            .WithMisdeclaredModule("QuestWorlds.Odd")
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_report_app_modules_or_an_io_package()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Sqlite",
                ModuleRole.DrivenAdapter,
                projectReferences: ["../QuestWorlds.Core/QuestWorlds.Core.csproj", "../QuestWorlds.Dice/QuestWorlds.Dice.csproj"],
                packageReferences: ["Microsoft.Data.Sqlite"])
            .WithModule("QuestWorlds.Core", ModuleRole.App)
            .WithModule("QuestWorlds.Dice", ModuleRole.App)
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_check_modules_that_are_not_driven_adapters()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Web", ModuleRole.DrivingAdapter, projectReferences: ["../QuestWorlds.Sqlite/QuestWorlds.Sqlite.csproj"])
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter)
            .Build();

        // Act
        var violations = DrivenAdapterDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, projectReferences: ["../QuestWorlds.Memory/QuestWorlds.Memory.csproj"])
            .WithModule("QuestWorlds.Memory", ModuleRole.DrivenAdapter)
            .Build();

        // Act
        var message = DrivenAdapterDependenciesRule.Rule.Describe(DrivenAdapterDependenciesRule.Check(solution));

        // Assert
        Assert.StartsWith(HEADER, message);
        Assert.EndsWith(REMEDY, message);
    }
}
