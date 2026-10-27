namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// The <c>QuestWorldsModuleRole</c> values a project file declares, as written, and what they amount to (ADR-0011 D1).
/// </summary>
/// <param name="Values">Every declared value, in project-file order.</param>
public sealed record RoleDeclaration(IReadOnlyList<string> Values)
{
    /// <summary>The role when exactly one valid value is declared; otherwise null.</summary>
    public ModuleRole? Role =>
        Values is [var only] && Enum.TryParse<ModuleRole>(only, out var role) && Enum.IsDefined(role)
            ? role
            : null;

    /// <summary>What is wrong with the declaration, phrased to follow the module's name; null when it declares one valid role.</summary>
    public string? Problem => Values switch
    {
        [] => "declares no <QuestWorldsModuleRole>",
        [var only] when Role is null => $"declares unknown role '{only}'",
        [_, _, ..] => $"declares {Values.Count} roles ({string.Join(", ", Values)})",
        _ => null
    };
}
