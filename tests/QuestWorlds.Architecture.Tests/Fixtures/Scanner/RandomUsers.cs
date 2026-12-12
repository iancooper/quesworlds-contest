namespace QuestWorlds.Architecture.Tests.Fixtures.Scanner;

/// <summary>An attribute whose argument is a type, so a fixture can use a type from a custom attribute.</summary>
[AttributeUsage(AttributeTargets.All)]
public sealed class TypeMarkerAttribute(Type type) : Attribute
{
    public Type Type { get; } = type;
}

public class FieldUser
{
    public Random? Rng;
}

public class ParameterUser
{
    public void Take(Random random) => _ = random;
}

public class NestedBaseTypeUser
{
    public class Inner : Random;
}

public class GenericArgumentUser
{
    public List<Random>? Items;
}

public class AttributeUser
{
    [TypeMarker(typeof(Random))]
    public void Tagged() { }
}

public class BodyUser
{
    public int Roll() => Random.Shared.Next();
}

public class AsyncUser
{
    public async Task<int> RollAsync()
    {
        await Task.Yield();
        return Random.Shared.Next();
    }
}

public class LambdaUser
{
    public Func<int> Create() => () => Random.Shared.Next();
}

public class LocalFunctionUser
{
    public int Roll()
    {
        return Local();

        static int Local() => Random.Shared.Next();
    }
}

public class IteratorUser
{
    public IEnumerable<int> Rolls()
    {
        yield return Random.Shared.Next();
    }
}
