namespace QuestWorlds.Architecture.Tests.Fixtures.DrivenAdapterPorts;

// Interfaces an adapter might declare (ADR-0011 D8). R4 bans a public one from a Driven adapter.

public interface IAmAPortDeclaredByAnAdapter
{
}

internal interface IAmAnInternalAdapterDetail
{
}

public interface IAmADrivingAdapterClient
{
}
