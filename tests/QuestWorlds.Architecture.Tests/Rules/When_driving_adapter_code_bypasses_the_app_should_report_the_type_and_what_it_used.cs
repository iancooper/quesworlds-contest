using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.DrivingAdapterBypass;
using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

public class When_driving_adapter_code_bypasses_the_app_should_report_the_type_and_what_it_used
{
    private const string FIXTURES = "QuestWorlds.Architecture.Tests.Fixtures.DrivingAdapterBypass.";
    private const string DRIVING_ADAPTER = "QuestWorlds.Web";

    private static readonly Dictionary<string, IReadOnlyList<string>> _roots = new()
    {
        [DRIVING_ADAPTER] = [FIXTURES + nameof(CompositionRoot), FIXTURES + nameof(CompositionRootWithHandler)],
    };

    private static Solution SolutionWith(params Type[] drivingAdapterTypes) =>
        new SolutionBuilder()
            .WithModule(
                "QuestWorlds.Resolution",
                ModuleRole.App,
                types: [FixtureTypes.Load<IAmADrivingPort>(), FixtureTypes.Load<IAmADrivenPort>(), FixtureTypes.Load<AppService>(), FixtureTypes.Load<AppValue>()])
            .WithModule(
                "QuestWorlds.SqliteSessionStore",
                ModuleRole.DrivenAdapter,
                types: [FixtureTypes.Load<StoreAdapter>(), FixtureTypes.Load(typeof(StoreRegistration))])
            .WithModule(DRIVING_ADAPTER, ModuleRole.DrivingAdapter, types: drivingAdapterTypes.Select(FixtureTypes.Load).ToList())
            .Build();

    public static TheoryData<Type, string> Bypasses => new()
    {
        { typeof(HubUsingADrivenPort), "HubUsingADrivenPort.Use uses " + FIXTURES + "IAmADrivenPort [driven port]" },
        { typeof(HubUsingADrivenAdapterType), "HubUsingADrivenAdapterType.Use uses " + FIXTURES + "StoreAdapter [driven adapter type]" },
        { typeof(HubUsingServiceCollection), "HubUsingServiceCollection.Add uses Microsoft.Extensions.DependencyInjection.IServiceCollection [service registration outside the composition root]" },
        { typeof(CompositionRootWithHandler), "CompositionRootWithHandler.Handler uses " + FIXTURES + "IAmADrivenPort [driven port]" },
    };

    [Theory]
    [MemberData(nameof(Bypasses))]
    public void Should_report_the_type_and_what_it_used(Type fixture, string expected)
    {
        // Arrange
        var solution = SolutionWith(fixture);

        // Act
        var violations = DrivingAdapterBypassRule.Check(solution, _roots);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Equal(FIXTURES + expected, violation.ToString());
    }

    [Fact]
    public void Should_not_report_the_composition_root_registering_a_driven_adapter()
    {
        // Arrange
        var solution = SolutionWith(typeof(CompositionRoot));

        // Act
        var violations = DrivingAdapterBypassRule.Check(solution, _roots);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_not_report_a_type_using_a_driving_port_and_app_value_types()
    {
        // Arrange
        var solution = SolutionWith(typeof(HubUsingDrivingPortAndAppValues));

        // Act
        var violations = DrivingAdapterBypassRule.Check(solution, _roots);

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Should_start_the_message_with_the_rule_and_end_with_its_remedy()
    {
        // Arrange
        var solution = SolutionWith(typeof(HubUsingADrivenPort));

        // Act
        var message = DrivingAdapterBypassRule.Rule.Describe(DrivingAdapterBypassRule.Check(solution, _roots));

        // Assert
        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "R7 Driving adapters reach the app only through driving ports — 1 violation:",
                "  " + FIXTURES + "HubUsingADrivenPort.Use uses " + FIXTURES + "IAmADrivenPort [driven port]",
                "  → Call a driving port the app declares; leave driven ports, Driven adapter types and service registration to the app and the composition root."),
            message);
    }
}
