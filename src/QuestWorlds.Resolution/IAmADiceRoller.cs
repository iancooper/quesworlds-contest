namespace QuestWorlds.Resolution;

/// <summary>
/// Driven port that supplies the dice rolls for a contest.
/// </summary>
public interface IAmADiceRoller
{
    /// <summary>
    /// Rolls two D20 dice - one for the player and one for the resistance.
    /// </summary>
    /// <returns>A DiceRolls value containing both roll results (1-20 each)</returns>
    DiceRolls Roll();
}
