using Microsoft.Extensions.DependencyInjection;

namespace QuestWorlds.Contest;

/// <summary>
/// Extension methods for registering the Contest module with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Contest module services to the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddContestModule(this IServiceCollection services)
    {
        services.AddSingleton<IAmAContestCoordinator, ContestCoordinator>();
        return services;
    }
}
