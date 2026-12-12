using QuestWorlds.Architecture.Tests.Model;

namespace QuestWorlds.Architecture.Tests.Rules;

/// <summary>
/// R7: Driving adapters reach the app only through driving ports (ADR-0011 D4, D5, FR6, FR7, AC6).
/// Stricter than FR7: no driving-adapter type, composition root included, may use a driven port.
/// </summary>
public static class DrivingAdapterBypassRule
{
    private const string SERVICE_COLLECTION = "Microsoft.Extensions.DependencyInjection.IServiceCollection";

    /// <summary>The rule's identity and remedy.</summary>
    public static ArchitectureRule Rule { get; } = new(
        "R7",
        "Driving adapters reach the app only through driving ports",
        "→ Call a driving port the app declares; leave driven ports, Driven adapter types and service registration to the app and the composition root.");

    /// <summary>The composition root of each Driving adapter, by module name: the full names of its types (ADR-0011 D4).</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> DefaultCompositionRoots { get; } =
        new Dictionary<string, IReadOnlyList<string>>
        {
            ["QuestWorlds.Web"] = ["Program", "QuestWorlds.Web.ServiceCollectionExtensions"],
        };

    /// <summary>Finds each use, by a Driving adapter type, of a driven port, and each use outside the composition root of a Driven adapter's type or of <c>IServiceCollection</c>.</summary>
    /// <param name="solution">The model to check.</param>
    /// <param name="compositionRoots">The composition root types per Driving adapter module; defaults to <see cref="DefaultCompositionRoots"/>. Compiler-generated nested types count as part of their root.</param>
    public static IReadOnlyList<Violation> Check(
        Solution solution,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? compositionRoots = null)
    {
        var roots = compositionRoots ?? DefaultCompositionRoots;
        var drivenPorts = solution.DrivenPorts.Select(port => port.FullName).ToHashSet();
        var drivenAdapterTypes = solution.Modules
            .Where(module => module.Role == ModuleRole.DrivenAdapter)
            .SelectMany(module => module.Types)
            .Select(type => type.FullName)
            .ToHashSet();

        var problems = new List<string>();
        foreach (var adapter in solution.Modules.Where(module => module.Role == ModuleRole.DrivingAdapter))
        {
            var rootTypes = roots.TryGetValue(adapter.Name, out var named) ? named : [];
            var uses = TypeUses.Of(adapter);
            foreach (var use in uses.Where(use => !IsShadowedByAMemberUse(use, uses)))
            {
                var outsideRoot = !rootTypes.Contains(use.SourceType);
                var category =
                    drivenPorts.Contains(use.UsedType) ? "driven port"
                    : outsideRoot && drivenAdapterTypes.Contains(use.UsedType) ? "driven adapter type"
                    : outsideRoot && use.UsedType == SERVICE_COLLECTION ? "service registration outside the composition root"
                    : null;

                if (category is not null)
                {
                    problems.Add($"{use.Source} uses {use.Api} [{category}]");
                }
            }
        }

        return Rule.Violations(problems.Distinct());
    }

    // A lambda's cached delegate field is a type-level use of the same API its member already reports; name only the member.
    private static bool IsShadowedByAMemberUse(Use use, IReadOnlyList<Use> uses) =>
        use.SourceMember is null
        && use.UsedMember is null
        && uses.Any(other => other.SourceType == use.SourceType && other.SourceMember is not null && other.Api == use.Api);
}
