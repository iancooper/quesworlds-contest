using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>One entry of the banned list: a whole type, a namespace prefix or a single member, with its category (ADR-0011 D6).</summary>
public sealed record BannedApi
{
    private readonly string _type;
    private readonly string? _member;
    private readonly bool _isNamespace;

    private BannedApi(ApiCategory category, string type, string? member, bool isNamespace)
    {
        Category = category;
        _type = type;
        _member = member;
        _isNamespace = isNamespace;
    }

    /// <summary>The category named in the failure message.</summary>
    public ApiCategory Category { get; }

    /// <summary>Bans a type and every member of it.</summary>
    public static BannedApi OfType(ApiCategory category, string fullName) => new(category, fullName, null, false);

    /// <summary>Bans every type in a namespace, nested namespaces included.</summary>
    public static BannedApi OfNamespace(ApiCategory category, string prefix) => new(category, prefix, null, true);

    /// <summary>Bans one member of a type, leaving the rest of the type allowed.</summary>
    public static BannedApi OfMember(ApiCategory category, string typeFullName, string member) => new(category, typeFullName, member, false);

    /// <summary>Whether this entry bans what the use reaches.</summary>
    public bool Matches(Use use) =>
        _isNamespace ? use.UsedType.StartsWith(_type + ".", StringComparison.Ordinal)
        : _member is null ? use.UsedType == _type
        : use.UsedType == _type && use.UsedMember == _member;
}
