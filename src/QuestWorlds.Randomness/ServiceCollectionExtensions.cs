using Microsoft.Extensions.DependencyInjection;

using QuestWorlds.Resolution;

namespace QuestWorlds.Randomness;

/// <summary>
/// Extension methods for registering the Randomness module with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Randomness module services to the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddRandomnessModule(this IServiceCollection services)
    {
        services.AddSingleton<IAmADiceRoller, DiceRoller>();
        return services;
    }
}
