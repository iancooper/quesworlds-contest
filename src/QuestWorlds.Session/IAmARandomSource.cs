namespace QuestWorlds.Session;

/// <summary>
/// Makes choices the application cannot predict. Implemented by a driven adapter;
/// QuestWorlds.Session declares this port and implements none of it.
/// </summary>
/// <remarks>
/// Session ids are the only barrier to joining someone else's game, so a production
/// implementation must be cryptographically strong: no caller may be able to predict
/// a choice from earlier ones. A predictable implementation is acceptable only as a test double.
/// </remarks>
public interface IAmARandomSource
{
    /// <summary>Returns an integer chosen uniformly from 0 (inclusive) to <paramref name="exclusiveMax"/> (exclusive).</summary>
    /// <param name="exclusiveMax">The exclusive upper bound; must be greater than zero.</param>
    /// <returns>An integer in the range [0, <paramref name="exclusiveMax"/>).</returns>
    int Next(int exclusiveMax);
}
