using System.Globalization;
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

        services.AddControllers();
        services.AddOpenApi();

        return services;
    }
}