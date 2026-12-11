namespace QuestWorlds.Session;

/// <summary>
/// Factory for creating Session module components.
/// </summary>
public static class SessionModule
{
    /// <summary>
    /// Creates an <see cref="ISessionCoordinator"/> over the supplied store and random source.
    /// </summary>
    /// <param name="store">The <see cref="IAmASessionStore"/> the coordinator keeps sessions in.</param>
    /// <param name="random">The <see cref="IAmARandomSource"/> session ids are composed from.</param>
    /// <returns>A coordinator with this module's internal dependencies supplied.</returns>
    /// <remarks>
    /// The store and the random source are parameters because this module contains no implementation
    /// of either port and so cannot supply a default (ADR-0008 D6, ADR-0013 D4).
    /// </remarks>
    public static ISessionCoordinator CreateCoordinator(IAmASessionStore store, IAmARandomSource random)
    {
        var idGenerator = new SessionIdGenerator(random);
        return new SessionCoordinator(idGenerator, store);
    }
}
