namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>The part a production module plays in the Ports and Adapters layout (ADR-0011 D1).</summary>
public enum ModuleRole
{
    /// <summary>Application core: owns the ports.</summary>
    App,

    /// <summary>Adapter that drives the application (calls a driving port).</summary>
    DrivingAdapter,

    /// <summary>Adapter driven by the application (implements a driven port).</summary>
    DrivenAdapter
}
