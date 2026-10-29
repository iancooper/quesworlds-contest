#pragma warning disable CA1822, IDE0060
using Microsoft.Extensions.DependencyInjection;

namespace QuestWorlds.Architecture.Tests.Fixtures.DrivingAdapterBypass;

// App, Driven adapter and Driving adapter types for R7 (ADR-0011 D4, D5, D8).

public interface IAmADrivingPort
{
}

public interface IAmADrivenPort
{
}

public sealed record AppValue(int Number);

public sealed class AppService : IAmADrivingPort
{
}

public sealed class StoreAdapter : IAmADrivenPort
{
}

public static class StoreRegistration
{
    public static IServiceCollection AddStore(this IServiceCollection services) => services;
}

// The composition root: registers through the adapter's Add method, and never names a driven port.
public static class CompositionRoot
{
    public static void Register(IServiceCollection services) => services.AddStore();
}

// The minimal-API loophole: a lambda inside the composition root whose signature uses a driven port.
public static class CompositionRootWithHandler
{
    public static Func<IAmADrivenPort, int> Handler() => port => 1;
}

public sealed class HubUsingADrivenPort
{
    public void Use(IAmADrivenPort port) => _ = port;
}

public sealed class HubUsingADrivenAdapterType
{
    public void Use(StoreAdapter adapter) => _ = adapter;
}

public sealed class HubUsingServiceCollection
{
    public void Add(IServiceCollection services) => _ = services;
}

public sealed class HubUsingDrivingPortAndAppValues
{
    public AppValue Roll(IAmADrivingPort port, AppValue value) => value;
}
