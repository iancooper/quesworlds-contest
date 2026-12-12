using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>
/// The list behind R2 (ADR-0011 D6), grouped by FR2 category. It is data: widening it is an edit here, in plain view.
/// A list is not complete: an I/O API that is not on it is not caught.
/// </summary>
public static class BannedApis
{
    private static readonly ApiCategory _fileSystem = ApiCategory.FileSystem;
    private static readonly ApiCategory _network = ApiCategory.Network;
    private static readonly ApiCategory _database = ApiCategory.Database;
    private static readonly ApiCategory _process = ApiCategory.ConsoleEnvironmentProcess;
    private static readonly ApiCategory _hosting = ApiCategory.WebHosting;
    private static readonly ApiCategory _randomness = ApiCategory.Randomness;
    private static readonly ApiCategory _clock = ApiCategory.Clock;

    /// <summary>Every banned entry.</summary>
    public static IReadOnlyList<BannedApi> All { get; } =
    [
        // File system. Stream, MemoryStream and readers and writers over a stream are in-memory, so they are allowed.
        // StreamReader and StreamWriter constructors that take a path are not yet told apart from the stream ones.
        BannedApi.OfType(_fileSystem, "System.IO.File"),
        BannedApi.OfType(_fileSystem, "System.IO.FileInfo"),
        BannedApi.OfType(_fileSystem, "System.IO.Directory"),
        BannedApi.OfType(_fileSystem, "System.IO.DirectoryInfo"),
        BannedApi.OfType(_fileSystem, "System.IO.FileStream"),
        BannedApi.OfType(_fileSystem, "System.IO.FileSystemWatcher"),
        BannedApi.OfType(_fileSystem, "System.IO.DriveInfo"),
        BannedApi.OfMember(_fileSystem, "System.IO.Path", "GetTempPath"),
        BannedApi.OfMember(_fileSystem, "System.IO.Path", "GetTempFileName"),

        // Network
        BannedApi.OfNamespace(_network, "System.Net"),

        // Database
        BannedApi.OfNamespace(_database, "System.Data"),
        BannedApi.OfNamespace(_database, "Microsoft.Data"),
        BannedApi.OfNamespace(_database, "Microsoft.EntityFrameworkCore"),

        // Console, environment, process
        BannedApi.OfType(_process, "System.Console"),
        BannedApi.OfType(_process, "System.Environment"),
        BannedApi.OfType(_process, "System.Diagnostics.Process"),
        BannedApi.OfType(_process, "System.Runtime.InteropServices.DllImportAttribute"),
        BannedApi.OfType(_process, "System.Runtime.InteropServices.LibraryImportAttribute"),

        // Web and hosting
        BannedApi.OfNamespace(_hosting, "Microsoft.AspNetCore"),
        BannedApi.OfNamespace(_hosting, "Microsoft.Extensions.Hosting"),
        BannedApi.OfNamespace(_hosting, "Microsoft.Extensions.Configuration"),

        // Randomness. Guid as a value is allowed; creating one is not. Hash codes are allowed (ADR-0011 D6).
        BannedApi.OfType(_randomness, "System.Random"),
        BannedApi.OfType(_randomness, "System.Security.Cryptography.RandomNumberGenerator"),
        BannedApi.OfMember(_randomness, "System.Guid", "NewGuid"),
        BannedApi.OfMember(_randomness, "System.Guid", "CreateVersion7"),

        // Clock. DateTime, DateTimeOffset, TimeSpan and TimeProvider as types are allowed.
        BannedApi.OfMember(_clock, "System.DateTime", "Now"),
        BannedApi.OfMember(_clock, "System.DateTime", "UtcNow"),
        BannedApi.OfMember(_clock, "System.DateTime", "Today"),
        BannedApi.OfMember(_clock, "System.DateTimeOffset", "Now"),
        BannedApi.OfMember(_clock, "System.DateTimeOffset", "UtcNow"),
        BannedApi.OfMember(_clock, "System.TimeProvider", "System"),
        BannedApi.OfType(_clock, "System.Diagnostics.Stopwatch"),
        BannedApi.OfType(_clock, "System.Threading.Timer"),
        BannedApi.OfType(_clock, "System.Timers.Timer"),
        BannedApi.OfMember(_clock, "System.Threading.Tasks.Task", "Delay"),
        BannedApi.OfMember(_clock, "System.Threading.Thread", "Sleep"),
    ];

    /// <summary>The category of the first entry that bans the use, or null when the use is allowed.</summary>
    public static ApiCategory? CategoryOf(Use use) =>
        All.FirstOrDefault(banned => banned.Matches(use))?.Category;
}
