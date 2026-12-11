namespace QuestWorlds.Architecture.Tests.Model;

public class When_loading_the_solution_should_find_every_production_module_with_its_role_and_references
{
    private static readonly string[] EXPECTED_MODULES =
    [
        "QuestWorlds.Contest",
        "QuestWorlds.Framing",
        "QuestWorlds.InMemorySessionStore",
        "QuestWorlds.Outcome",
        "QuestWorlds.Randomness",
        "QuestWorlds.Resolution",
        "QuestWorlds.Session",
        "QuestWorlds.SqliteSessionStore",
        "QuestWorlds.Web"
    ];

    [Fact]
    public void Should_find_exactly_the_production_modules_and_no_test_projects()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var names = solution.Modules.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        // Assert
        Assert.Equal(EXPECTED_MODULES, names);
    }

    [Fact]
    public void Session_should_be_an_app_module_with_no_project_references_and_one_package()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var session = solution.Module("QuestWorlds.Session");

        // Assert
        Assert.Equal(ModuleRole.App, session.Role);
        Assert.Empty(session.ProjectReferences);
        Assert.Equal(["Microsoft.Extensions.DependencyInjection.Abstractions"], session.PackageReferences);
    }

    [Fact]
    public void Web_should_be_a_driving_adapter_on_the_web_sdk_referencing_both_stores()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var web = solution.Module("QuestWorlds.Web");

        // Assert
        Assert.Equal(ModuleRole.DrivingAdapter, web.Role);
        Assert.Equal("Microsoft.NET.Sdk.Web", web.Sdk);
        Assert.Contains(web.ProjectReferences, r => r.Name == "QuestWorlds.InMemorySessionStore");
        Assert.Contains(web.ProjectReferences, r => r.Name == "QuestWorlds.SqliteSessionStore");
    }

    [Fact]
    public void Session_should_have_its_types_loaded_from_its_assembly()
    {
        // Arrange
        var solution = SolutionLoader.Current;

        // Act
        var session = solution.Module("QuestWorlds.Session");

        // Assert
        Assert.Contains(session.Types, t => t.FullName == "QuestWorlds.Session.SessionCoordinator");
    }
}
