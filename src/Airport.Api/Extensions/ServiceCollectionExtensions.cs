using System.Globalization;
using Airport.Api.ErrorHandling;
using Airport.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Serilog;
using Serilog.Formatting.Compact;
using Serilog.Sinks.SystemConsole.Themes;

namespace Airport.Api.Extensions;

/// <summary>
/// Registers the services of the API layer with the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddLogging(configuration, environment);
        services.AddControllers();
        services.AddOpenApi();
        services.AddErrorHandling();
        services.AddAuth();

        return services;
    }

    private static void AddAuth(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme);

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());

        new IdentityBuilder(typeof(ApplicationUser), typeof(IdentityRole<Guid>), services)
            .AddApiEndpoints();
    }

    private static void AddLogging(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSerilog((serviceProvider, config) =>
        {
            config
                .ReadFrom.Configuration(configuration)
                .ReadFrom.Services(serviceProvider)
                .Enrich.FromLogContext();

            if (environment.IsDevelopment())
            {
                config.WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {ProblemDetail:l}{NewLine}{Exception}",
                    formatProvider: CultureInfo.InvariantCulture,
                    theme: AnsiConsoleTheme.Code);
            }
            else
            {
                // one JSON object per line and every property becomes searchable
                config.WriteTo.Console(new CompactJsonFormatter());

                // a new file every day, or sooner when a file reaches 100 MB; the last 31 files are kept
                config.WriteTo.File(
                    new CompactJsonFormatter(),
                    Path.Combine(AppContext.BaseDirectory, "logs", "airport-.log"),
                    rollingInterval: RollingInterval.Day,
                    rollOnFileSizeLimit: true,
                    fileSizeLimitBytes: 100 * 1024 * 1024,
                    retainedFileCountLimit: 31);
            }
        });
    }

    private static void AddErrorHandling(this IServiceCollection services)
    {
        // Runs for every ProblemDetails response: from GlobalExceptionHandler, [ApiController] validation,
        // status code pages (404/405) and, later, authentication. TryAdd keeps a code that was already set.
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions.TryAdd("code", context.HttpContext.Response.StatusCode switch
            {
                StatusCodes.Status400BadRequest => "validation_failed",
                StatusCodes.Status401Unauthorized => "unauthorized",
                StatusCodes.Status403Forbidden => "forbidden",
                StatusCodes.Status404NotFound => "not_found",
                StatusCodes.Status405MethodNotAllowed => "method_not_allowed",
                StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
                >= StatusCodes.Status500InternalServerError => "server_error",
                _ => "error"
            }));

        services.AddExceptionHandler<GlobalExceptionHandler>();
    }
}