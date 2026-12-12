namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// One place where code reaches a type or a member of a type, named for the member the author wrote (ADR-0011 D3).
/// </summary>
/// <param name="UsedType">Full name of the type that is used, such as <c>System.Random</c>; generic types use their definition, such as <c>System.Collections.Generic.List`1</c>.</param>
/// <param name="UsedMember">The member of <paramref name="UsedType"/> that is used, or null when the type itself is. Property accessors are named for the property, so <c>get_Shared</c> is <c>Shared</c>.</param>
/// <param name="SourceType">Full name of the type the author wrote that made the use; compiler-generated types report their enclosing author type.</param>
/// <param name="SourceMember">The author's member that made the use, or null when the type declaration did (a base type, an interface or an attribute on the type). Compiler-generated code reports the author's method, so a use in <c>MoveNext</c> is reported against the async method.</param>
public sealed record Use(string UsedType, string? UsedMember, string SourceType, string? SourceMember)
{
    /// <summary>The used API as written in code, such as <c>System.Random.Shared</c>.</summary>
    public string Api => UsedMember is null ? UsedType : $"{UsedType}.{UsedMember}";

    /// <summary>The source as written in code, such as <c>Acme.Dice.Roll</c>.</summary>
    public string Source => SourceMember is null ? SourceType : $"{SourceType}.{SourceMember}";

    /// <inheritdoc />
    public override string ToString() => $"{Source} uses {Api}";
}
