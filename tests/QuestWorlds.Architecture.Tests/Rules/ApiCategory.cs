namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>The kind of I/O or non-determinism a banned API stands for (FR2); it is named in R2's failure message.</summary>
/// <param name="Label">How the category reads in a message, such as "randomness".</param>
public readonly record struct ApiCategory(string Label)
{
    /// <summary>File system access.</summary>
    public static ApiCategory FileSystem { get; } = new("file system");

    /// <summary>Network access.</summary>
    public static ApiCategory Network { get; } = new("network");

    /// <summary>Database access.</summary>
    public static ApiCategory Database { get; } = new("database");

    /// <summary>Console, environment variables and processes.</summary>
    public static ApiCategory ConsoleEnvironmentProcess { get; } = new("console/environment/process");

    /// <summary>Web and hosting frameworks.</summary>
    public static ApiCategory WebHosting { get; } = new("web/hosting");

    /// <summary>Sources of randomness.</summary>
    public static ApiCategory Randomness { get; } = new("randomness");

    /// <summary>The system clock and timers.</summary>
    public static ApiCategory Clock { get; } = new("clock");

    /// <inheritdoc />
    public override string ToString() => Label;
}
