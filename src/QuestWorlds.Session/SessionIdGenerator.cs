namespace QuestWorlds.Session;

internal class SessionIdGenerator
{
    private const string ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int ID_LENGTH = 6;

    private readonly IAmARandomSource _random;

    public SessionIdGenerator(IAmARandomSource random)
    {
        _random = random;
    }

    public string Generate()
    {
        var chars = new char[ID_LENGTH];
        for (var i = 0; i < ID_LENGTH; i++)
        {
            chars[i] = ALPHABET[_random.Next(ALPHABET.Length)];
        }
        return new string(chars);
    }
}
