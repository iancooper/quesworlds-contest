using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.AppIo;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_an_app_type_uses_a_banned_api_should_report_the_member_and_its_category
{
    private const string FIXTURES = "QuestWorlds.Architecture.Tests.Fixtures.AppIo.";

    public static TheoryData<Type, string> BannedUses => new()
    {
        { typeof(FileSystemUser), "FileSystemUser.Read uses System.IO.File.ReadAllText [file system]" },
        { typeof(NetworkUser), "NetworkUser.Send uses System.Net.Http.HttpClient [network]" },
        { typeof(DatabaseUser), "DatabaseUser.Open uses System.Data.IDbConnection [database]" },
        { typeof(EnvironmentUser), "EnvironmentUser.Read uses System.Environment.GetEnvironmentVariable [console/environment/process]" },
        { typeof(HostingUser), "HostingUser.Start uses Microsoft.Extensions.Hosting.IHost [web/hosting]" },
        { typeof(SharedRandomUser), "SharedRandomUser.Roll uses System.Random.Shared [randomness]" },
        { typeof(CryptoRandomUser), "CryptoRandomUser.Fill uses System.Security.Cryptography.RandomNumberGenerator.Fill [randomness]" },
        { typeof(GuidUser), "GuidUser.Make uses System.Guid.NewGuid [randomness]" },
        { typeof(UtcNowUser), "UtcNowUser.Now uses System.DateTime.UtcNow [clock]" },
        { typeof(DelayUser), "DelayUser.Wait uses System.Threading.Tasks.Task.Delay [clock]" },
    };

    [Theory]
    [MemberData(nameof(BannedUses))]
    public void Should_report_the_member_the_api_and_its_category_for_an_app_type(Type fixture, string expected)
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, types: [FixtureTypes.Load(fixture)])
            .Build();

        // Act
        var violations = AppIoRule.Check(solution);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal(FIXTURES + expected, violation.ToString());
    }

    [Theory]
    [MemberData(nameof(BannedUses))]
    public void Should_not_report_the_same_type_in_a_driven_adapter(Type fixture, string expected)
    {
        // Arrange
        _ = expected;
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Sqlite", ModuleRole.DrivenAdapter, types: [FixtureTypes.Load(fixture)])
            .Build();

        // Act
        var violations = AppIoRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, types: [FixtureTypes.Load<SharedRandomUser>()])
            .Build();

        // Act
        var message = AppIoRule.Rule.Describe(AppIoRule.Check(solution));

        // Assert
        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "R2 The app does no I/O — 1 violation:",
                "  " + FIXTURES + "SharedRandomUser.Roll uses System.Random.Shared [randomness]",
                "  → Put this behind a driven port declared in the app, and implement it in a driven adapter."),
            message);
    }
}
