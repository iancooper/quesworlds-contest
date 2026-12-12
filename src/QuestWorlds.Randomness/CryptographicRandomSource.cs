using System.Security.Cryptography;

using QuestWorlds.Session;

namespace QuestWorlds.Randomness;

/// <summary>
/// Chooses with the operating system's cryptographic generator, so choices cannot be predicted
/// from earlier ones. It uses <see cref="RandomNumberGenerator"/>, never <see cref="Random"/>.
/// </summary>
internal class CryptographicRandomSource : IAmARandomSource
{
    public int Next(int exclusiveMax) => RandomNumberGenerator.GetInt32(exclusiveMax);
}
