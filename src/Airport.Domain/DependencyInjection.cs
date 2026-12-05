using Microsoft.Extensions.DependencyInjection;

namespace Airport.Domain;

/// <summary>
/// Registers the services of the Domain layer with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        return services;
    }
}