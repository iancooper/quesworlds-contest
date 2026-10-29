using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// The scanner (ADR-0011 D3): finds every use a type makes, in its signatures and in its IL, and names each for the member the author wrote.
/// </summary>
public static partial class TypeUses
{
    /// <summary>Every use made by every type in the module. Types are walked once each, nested types included.</summary>
    public static IReadOnlyList<Use> Of(Module module) =>
        module.Types.Where(type => type.DeclaringType is null).SelectMany(Of).ToList();

    /// <summary>Every use made by the type and by its nested types, including compiler-generated ones such as async state machines and lambda holders.</summary>
    public static IReadOnlyList<Use> Of(TypeDefinition type)
    {
        var uses = new HashSet<Use>();
        ScanTypeAndNested(type, uses);
        return uses.ToList();
    }

    private static void ScanTypeAndNested(TypeDefinition type, HashSet<Use> uses)
    {
        var scan = new Scan(type, uses);
        scan.ScanDeclaration();

        foreach (var nested in type.NestedTypes)
        {
            ScanTypeAndNested(nested, uses);
        }
    }

    private static bool IsCompilerGenerated(TypeDefinition type) =>
        type.Name.StartsWith('<') || type.CustomAttributes.Any(a => a.AttributeType.Name == "CompilerGeneratedAttribute");

    // "<RollAsync>d__3", "<Create>b__0_0" and "<<Roll>g__Local|0_0>d" all begin with the author's name in angle brackets.
    [GeneratedRegex("^<+([^<>]+)>")]
    private static partial Regex AuthorsName();

    private sealed class Scan
    {
        private readonly TypeDefinition _type;
        private readonly HashSet<Use> _uses;
        private readonly string _sourceType;

        public Scan(TypeDefinition type, HashSet<Use> uses)
        {
            _type = type;
            _uses = uses;
            _sourceType = AuthorType(type).FullName;
        }

        public void ScanDeclaration()
        {
            var typeName = TypeLevelMember();
            AddType(_type.BaseType, typeName);
            foreach (var @interface in _type.Interfaces)
            {
                AddType(@interface.InterfaceType, typeName);
                AddAttributes(@interface, typeName);
            }

            AddAttributes(_type, typeName);
            AddGenericParameters(_type.GenericParameters, typeName);

            foreach (var field in _type.Fields)
            {
                var name = MemberNameInside(field.Name);
                AddType(field.FieldType, name);
                AddAttributes(field, name);
            }

            foreach (var property in _type.Properties)
            {
                AddType(property.PropertyType, property.Name);
                AddAttributes(property, property.Name);
            }

            foreach (var @event in _type.Events)
            {
                AddType(@event.EventType, @event.Name);
                AddAttributes(@event, @event.Name);
            }

            foreach (var method in _type.Methods)
            {
                ScanMethod(method);
            }
        }

        private void ScanMethod(MethodDefinition method)
        {
            var name = MemberNameInside(AccessorOwner(method) ?? method.Name);

            AddType(method.ReturnType, name);
            AddAttributes(method, name);
            AddAttributes(method.MethodReturnType, name);
            AddGenericParameters(method.GenericParameters, name);
            foreach (var parameter in method.Parameters)
            {
                AddType(parameter.ParameterType, name);
                AddAttributes(parameter, name);
            }

            if (!method.HasBody)
            {
                return;
            }

            foreach (var variable in method.Body.Variables)
            {
                AddType(variable.VariableType, name);
            }

            foreach (var handler in method.Body.ExceptionHandlers)
            {
                AddType(handler.CatchType, name);
            }

            foreach (var instruction in method.Body.Instructions)
            {
                switch (instruction.Operand)
                {
                    case MethodReference called:
                        AddMember(called.DeclaringType, called.Name, name);
                        if (called is GenericInstanceMethod generic)
                        {
                            generic.GenericArguments.ToList().ForEach(argument => AddType(argument, name));
                        }

                        break;
                    case FieldReference field:
                        AddMember(field.DeclaringType, field.Name, name);
                        break;
                    case TypeReference type:
                        AddType(type, name);
                        break;
                }
            }
        }

        private void AddGenericParameters(IEnumerable<GenericParameter> parameters, string? source)
        {
            foreach (var parameter in parameters)
            {
                foreach (var constraint in parameter.Constraints)
                {
                    AddType(constraint.ConstraintType, source);
                }
            }
        }

        private void AddAttributes(ICustomAttributeProvider provider, string? source)
        {
            if (!provider.HasCustomAttributes)
            {
                return;
            }

            foreach (var attribute in provider.CustomAttributes)
            {
                AddType(attribute.AttributeType, source);
                foreach (var argument in attribute.ConstructorArguments
                             .Concat(attribute.Fields.Select(f => f.Argument))
                             .Concat(attribute.Properties.Select(p => p.Argument)))
                {
                    AddAttributeArgument(argument, source);
                }
            }
        }

        private void AddAttributeArgument(CustomAttributeArgument argument, string? source)
        {
            AddType(argument.Type, source);
            switch (argument.Value)
            {
                case TypeReference type:
                    AddType(type, source);
                    break;
                case CustomAttributeArgument nested:
                    AddAttributeArgument(nested, source);
                    break;
                case CustomAttributeArgument[] items:
                    foreach (var item in items)
                    {
                        AddAttributeArgument(item, source);
                    }

                    break;
            }
        }

        private void AddMember(TypeReference declaringType, string memberName, string? source)
        {
            if (TypeName(declaringType) is { } typeName)
            {
                _uses.Add(new Use(typeName, ApiMemberName(memberName), _sourceType, source));
            }

            AddTypeArguments(declaringType, source);
        }

        private void AddType(TypeReference? type, string? source)
        {
            if (type is null)
            {
                return;
            }

            if (TypeName(type) is { } name)
            {
                _uses.Add(new Use(name, null, _sourceType, source));
            }

            AddTypeArguments(type, source);
        }

        // Generic arguments, and the element types and modifiers wrapped around a type, are uses in their own right.
        private void AddTypeArguments(TypeReference type, string? source)
        {
            switch (type)
            {
                case GenericInstanceType generic:
                    generic.GenericArguments.ToList().ForEach(argument => AddType(argument, source));
                    AddTypeArguments(generic.ElementType, source);
                    break;
                case IModifierType modifier:
                    AddType(modifier.ModifierType, source);
                    AddTypeArguments(modifier.ElementType, source);
                    break;
                case TypeSpecification specification:
                    AddTypeArguments(specification.ElementType, source);
                    break;
            }
        }

        // The type that is used once generic arguments, arrays and references are peeled away; null for a generic parameter.
        private static string? TypeName(TypeReference type) => type switch
        {
            GenericParameter => null,
            TypeSpecification specification => TypeName(specification.ElementType),
            _ => type.FullName,
        };

        private static string ApiMemberName(string name) =>
            name.StartsWith("get_") || name.StartsWith("set_") ? name[4..]
            : name.StartsWith("add_") ? name[4..]
            : name.StartsWith("remove_") ? name[7..]
            : name;

        private static string? AccessorOwner(MethodDefinition method)
        {
            var type = method.DeclaringType;
            return type.Properties.FirstOrDefault(p => p.GetMethod == method || p.SetMethod == method)?.Name
                   ?? type.Events.FirstOrDefault(e => e.AddMethod == method || e.RemoveMethod == method)?.Name;
        }

        private static TypeDefinition AuthorType(TypeDefinition type)
        {
            while (IsCompilerGenerated(type) && type.DeclaringType is not null)
            {
                type = type.DeclaringType;
            }

            return type;
        }

        // A member maps to the author's method named in its own name (a local function the compiler hoisted into the
        // author's type) or, inside a compiler-generated type, in its type's name. Otherwise it is its own name.
        private string? MemberNameInside(string memberName)
        {
            var own = AuthorsName().Match(memberName);
            if (own.Success)
            {
                return own.Groups[1].Value;
            }

            return IsCompilerGenerated(_type) ? EnclosingMethodOfType() ?? FallbackMember(memberName) : memberName;
        }

        // A type's own declaration, such as its base type: it belongs to a member only in a generated type.
        private string? TypeLevelMember() => IsCompilerGenerated(_type) ? EnclosingMethodOfType() : null;

        private string? EnclosingMethodOfType()
        {
            var owner = AuthorsName().Match(_type.Name);
            return owner.Success ? owner.Groups[1].Value : null;
        }

        // A member of a holder type such as a lambda display class: its own name, unless that is compiler plumbing.
        private static string? FallbackMember(string memberName) =>
            memberName.StartsWith('<') || memberName.StartsWith('.') ? null : memberName;
    }
}
