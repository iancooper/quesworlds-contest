#pragma warning disable CA1822, IDE0060
namespace QuestWorlds.Architecture.Tests.Fixtures.AppIoAllowed;

// In-memory and value uses of the types R2 bans members of (ADR-0011 D6 "Explicitly allowed").

public class MemoryStreamUser
{
    public long Length() => new MemoryStream([1, 2, 3]).Length;
}

public class StreamReaderUser
{
    public string? ReadFirstLine(Stream stream) => new StreamReader(stream).ReadLine();
}

public class GuidValueUser
{
    public Guid Echo(Guid id) => id;
}

public class GuidParseUser
{
    public Guid Read(string text) => Guid.Parse(text);
}

public class DateTimeValueUser
{
    public DateTime Next(DateTime at) => at.AddDays(1);
}

public class TimeSpanUser
{
    public TimeSpan Span() => TimeSpan.FromMinutes(5);
}

public class TimeProviderUser(TimeProvider time)
{
    public TimeProvider Time { get; } = time;
}

public record ARecord(string Name, int Count);

public class RecordHashUser
{
    public int Hash(ARecord value) => value.GetHashCode();
}
