using Microsoft.Extensions.DependencyInjection;

namespace Airport.Infrastructure;

/// <summary>
/// Registers the services of the Infrastructure layer with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        return services;
    }
}