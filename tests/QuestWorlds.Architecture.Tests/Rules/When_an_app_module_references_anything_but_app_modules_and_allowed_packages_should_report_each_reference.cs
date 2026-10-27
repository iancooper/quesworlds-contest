using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_an_app_module_references_anything_but_app_modules_and_allowed_packages_should_report_each_reference
{
    private const string HEADER = "R3 The app depends only on the app — 1 violation:";
    private const string REMEDY = "→ Remove the reference: the app may reference only other App modules, allow-listed packages, and no shared framework.";

    [Fact]
    public void Should_report_a_project_reference_to_a_driven_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, projectReferences: ["../QuestWorlds.Sqlite/QuestWorlds.Sqlite.csproj"])
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter)
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core references QuestWorlds.Sqlite, a DrivenAdapter module", violation.ToString());
    }

    [Fact]
    public void Should_report_a_project_reference_to_a_driving_adapter()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, projectReferences: ["../QuestWorlds.Web/QuestWorlds.Web.csproj"])
            .WithModule("QuestWorlds.Web", ModuleRole.DrivingAdapter)
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core references QuestWorlds.Web, a DrivingAdapter module", violation.ToString());
    }

    [Fact]
    public void Should_report_a_package_that_is_not_on_the_allow_list()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, packageReferences: ["Microsoft.Data.Sqlite"])
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core references package Microsoft.Data.Sqlite, which is not on the allow-list", violation.ToString());
    }

    [Fact]
    public void Should_report_any_framework_reference()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, frameworkReferences: ["Microsoft.AspNetCore.App"])
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core references framework Microsoft.AspNetCore.App", violation.ToString());
    }

    [Fact]
    public void Should_report_an_sdk_other_than_the_plain_sdk()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, sdk: "Microsoft.NET.Sdk.Web")
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core uses SDK Microsoft.NET.Sdk.Web, not Microsoft.NET.Sdk", violation.ToString());
    }

    [Fact]
    public void Should_report_a_project_reference_to_a_project_that_is_not_in_the_solution()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, projectReferences: ["../Elsewhere/Elsewhere.csproj"])
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Contains("QuestWorlds.Core references Elsewhere, which is not a production module", violation.ToString());
    }

    [Fact]
    public void Should_leave_a_reference_to_a_module_without_a_valid_role_to_the_role_rule()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, projectReferences: ["../QuestWorlds.Odd/QuestWorlds.Odd.csproj"])
            .WithMisdeclaredModule("QuestWorlds.Odd")
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_report_another_app_module_or_an_allowed_package()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Core",
                ModuleRole.App,
                projectReferences: ["../QuestWorlds.Dice/QuestWorlds.Dice.csproj"],
                packageReferences: ["Microsoft.Extensions.DependencyInjection.Abstractions"])
            .WithModule("QuestWorlds.Dice", ModuleRole.App)
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_check_modules_that_are_not_the_app()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, sdk: "Microsoft.NET.Sdk.Web", packageReferences: ["Microsoft.Data.Sqlite"])
            .Build();

        // Act
        var violations = AppDependenciesRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, packageReferences: ["Microsoft.Data.Sqlite"])
            .Build();

        // Act
        var message = AppDependenciesRule.Rule.Describe(AppDependenciesRule.Check(solution));

        // Assert
        Assert.StartsWith(HEADER, message);
        Assert.EndsWith(REMEDY, message);
    }
}
