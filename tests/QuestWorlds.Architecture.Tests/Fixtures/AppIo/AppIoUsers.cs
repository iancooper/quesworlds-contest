#pragma warning disable CA1822, IDE0060
using System.Data;
using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;

namespace QuestWorlds.Architecture.Tests.Fixtures.AppIo;

// One fixture per banned-API category (ADR-0011 D6, D8). Each member makes exactly one banned use.

public class FileSystemUser
{
    public string Read() => File.ReadAllText("a.txt");
}

public class NetworkUser
{
    public void Send(HttpClient client) => _ = client;
}

public class DatabaseUser
{
    public void Open(IDbConnection connection) => _ = connection;
}

public class EnvironmentUser
{
    public string? Read() => Environment.GetEnvironmentVariable("HOME");
}

public class HostingUser
{
    public void Start(IHost host) => _ = host;
}

public class SharedRandomUser
{
    public void Roll() => _ = Random.Shared;
}

public class CryptoRandomUser
{
    public void Fill(byte[] bytes) => RandomNumberGenerator.Fill(bytes);
}

public class GuidUser
{
    public Guid Make() => Guid.NewGuid();
}

public class UtcNowUser
{
    public DateTime Now() => DateTime.UtcNow;
}

public class DelayUser
{
    public Task Wait() => Task.Delay(1);
}
