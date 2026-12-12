namespace QuestWorlds.Architecture.Tests.Fixtures.AppPorts;

// App and adapter types for R5 and the driving/driven classification (ADR-0011 D4, D8).

public interface IAmADrivingPort
{
}

public interface IAmADrivenPort
{
}

public interface IAmAnotherDrivenPort
{
}

internal interface IAmAnInternalInterface
{
}

public sealed class AppServiceImplementingADrivingPort : IAmADrivingPort
{
}

public sealed class AdapterImplementingADrivenPort : IAmADrivenPort
{
}

public sealed class AdapterImplementingBothDrivenPorts : IAmADrivenPort, IAmAnotherDrivenPort
{
}

public sealed class AdapterImplementingADrivingPort : IAmADrivingPort
{
}

public sealed class AdapterImplementingNothing
{
}
