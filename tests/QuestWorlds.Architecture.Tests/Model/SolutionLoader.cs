using System.Xml.Linq;
using Mono.Cecil;

namespace QuestWorlds.Architecture.Tests.Model;

/// <summary>
/// The only I/O in the architecture tests: finds the repo root, reads project files, and opens assemblies
/// from the test's output directory (ADR-0011 D2, D3).
/// </summary>
public static class SolutionLoader
{
    private const string SOLUTION_FILE = "QuestWorlds.slnx";
    private const string ROLE_PROPERTY = "QuestWorldsModuleRole";

    private static readonly Lazy<Solution> _current = new(CreateCurrent);

    /// <summary>The solution, loaded once per run and disposed when the process exits.</summary>
    public static Solution Current => _current.Value;

    /// <summary>Loads the solution found by walking up from <paramref name="startDirectory"/>.</summary>
    public static Solution Load(string startDirectory, string assemblyDirectory)
    {
        var root = FindRepositoryRoot(startDirectory);
        var assemblies = new List<IDisposable>();
        var modules = Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(path => Directory.GetParent(path)?.Parent?.Name == "src")
            .Order(StringComparer.Ordinal)
            .Select(path => LoadModule(path, assemblyDirectory, assemblies))
            .ToList();
        return new Solution(modules, assemblies);
    }

    private static Solution CreateCurrent()
    {
        var solution = Load(AppContext.BaseDirectory, AppContext.BaseDirectory);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => solution.Dispose();
        return solution;
    }

    private static string FindRepositoryRoot(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, SOLUTION_FILE)))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException($"Could not find {SOLUTION_FILE} above {startDirectory}.");
    }

    private static Module LoadModule(string projectPath, string assemblyDirectory, List<IDisposable> assemblies)
    {
        var project = XDocument.Load(projectPath).Root!;
        var name = Path.GetFileNameWithoutExtension(projectPath);

        return new Module(
            name,
            ReadRole(project),
            project.Attribute("Sdk")?.Value ?? string.Empty,
            IncludesOf(project, "ProjectReference").Select(p => Path.GetFileNameWithoutExtension(p.Replace('\\', '/'))).ToList(),
            IncludesOf(project, "PackageReference"),
            IncludesOf(project, "FrameworkReference"),
            LoadTypes(Path.Combine(assemblyDirectory, name + ".dll"), assemblies));
    }

    private static ModuleRole? ReadRole(XElement project)
    {
        var value = project.Descendants(ROLE_PROPERTY).SingleOrDefault()?.Value.Trim();
        return Enum.TryParse<ModuleRole>(value, out var role) && Enum.IsDefined(role) ? role : null;
    }

    private static List<string> IncludesOf(XElement project, string element) =>
        project.Descendants(element).Select(e => e.Attribute("Include")?.Value).OfType<string>().ToList();

    private static List<TypeDefinition> LoadTypes(string assemblyPath, List<IDisposable> assemblies)
    {
        if (!File.Exists(assemblyPath))
        {
            return [];
        }

        var module = ModuleDefinition.ReadModule(assemblyPath);
        assemblies.Add(module);
        return module.GetTypes().ToList();
    }
}
