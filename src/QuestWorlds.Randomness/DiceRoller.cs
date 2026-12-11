using QuestWorlds.Resolution;

namespace QuestWorlds.Randomness;

internal class DiceRoller : IAmADiceRoller
{
    public DiceRolls Roll() =>
        new(
            PlayerRoll: Random.Shared.Next(1, 21),
            ResistanceRoll: Random.Shared.Next(1, 21));
}
