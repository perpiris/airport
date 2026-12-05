using Airport.Infrastructure.Identity;
using Airport.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Airport.Infrastructure;

/// <summary>
/// Registers the services of the Infrastructure layer with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Tag of the health checks that must pass before the app can take traffic (see /health/ready).
    /// </summary>
    public const string ReadyHealthCheckTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddIdentity(configuration);

        return services;
    }

    private static void AddIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AirportDbContext>();

        // The password rules come from "Identity:Password" in appsettings
        services.Configure<IdentityOptions>(options => configuration.GetSection("Identity:Password").Bind(options.Password));
    }

    private static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Airport")
            ?? throw new InvalidOperationException("Connection string 'Airport' is not configured.");

        services.AddDbContext<AirportDbContext>(options => options.UseSqlServer(connectionString));

        services.AddHealthChecks()
            .AddDbContextCheck<AirportDbContext>("sqlserver", tags: [ReadyHealthCheckTag]);
    }
}