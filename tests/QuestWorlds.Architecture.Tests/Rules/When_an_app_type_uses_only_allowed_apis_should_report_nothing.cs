using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.AppIoAllowed;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_an_app_type_uses_only_allowed_apis_should_report_nothing
{
    public static TheoryData<Type> AllowedUses => new()
    {
        typeof(MemoryStreamUser),
        typeof(StreamReaderUser),
        typeof(GuidValueUser),
        typeof(GuidParseUser),
        typeof(DateTimeValueUser),
        typeof(TimeSpanUser),
        typeof(TimeProviderUser),
        typeof(ARecord),
        typeof(RecordHashUser),
    };

    [Theory]
    [MemberData(nameof(AllowedUses))]
    public void Should_report_no_violation_for_an_in_memory_or_value_use(Type fixture)
    {
        // Arrange
        var solution = new SolutionBuilder()
            .WithModule("QuestWorlds.Core", ModuleRole.App, types: [FixtureTypes.Load(fixture)])
            .Build();

        // Act
        var violations = AppIoRule.Check(solution);

        // Assert
        Assert.Empty(violations);
    }
}
