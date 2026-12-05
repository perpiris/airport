using Microsoft.Extensions.DependencyInjection;

namespace Airport.Application;

/// <summary>
/// Registers the services of the Application layer with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}