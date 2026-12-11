using QuestWorlds.Resolution;

namespace QuestWorlds.Randomness;

/// <summary>
/// Factory for creating Randomness module components.
/// </summary>
public static class RandomnessModule
{
    /// <summary>
    /// Creates a new dice roller instance.
    /// </summary>
    public static IAmADiceRoller CreateRoller() => new DiceRoller();
}
