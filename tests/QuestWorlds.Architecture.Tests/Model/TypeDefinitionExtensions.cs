using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>Questions the model asks of a Cecil type.</summary>
public static class TypeDefinitionExtensions
{
    /// <summary>Whether <paramref name="type"/> lists <paramref name="contract"/> among its interfaces.</summary>
    public static bool Implements(this TypeDefinition type, TypeDefinition contract) =>
        type.Interfaces.Any(implemented => implemented.InterfaceType.FullName == contract.FullName);
}
