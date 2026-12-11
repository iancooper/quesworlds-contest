using QuestWorlds.Session;

namespace QuestWorlds.Contest.Tests;

/// <summary>
/// A predictable <see cref="IAmARandomSource"/> for the Session module's port; session ids are not
/// what these tests are about, so it counts upward, which keeps every id distinct.
/// </summary>
internal sealed class FixedRandomSource : IAmARandomSource
{
    private int _next;

    public int Next(int exclusiveMax) => _next++ % exclusiveMax;
}
