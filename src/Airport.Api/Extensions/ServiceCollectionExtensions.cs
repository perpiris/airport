using System.Globalization;
using Airport.Api.ErrorHandling;
using Airport.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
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
        services.AddObservability(configuration);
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
        services.AddLogging(logging => logging.ClearProviders());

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
        },
        // Every event Serilog accepts is also handed to the other logger providers, including OpenTelemetry's:
        // logs reach the OTLP backend with their TraceId and SpanId, next to the trace they belong to.
        writeToProviders: true);
    }

    private static void AddObservability(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOpenTelemetry()
            // Every span, metric and log carries service.name, so one backend can tell services apart.
            .ConfigureResource(resource => resource.AddService(serviceName: "Airport.Api"))
            .WithTracing(tracing => tracing
                // The root span of every request. Health checks are probed every few seconds, so they're dropped.
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                // HttpClient creates its own spans since .NET 9; listening to its source is enough.
                .AddSource("System.Net.Http")
                // Turns SqlClient's diagnostic events into spans. EF Core goes through SqlClient,
                // so every query and SaveChanges shows up.
                .AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics
                // ASP.NET Core, Kestrel, HttpClient and the runtime publish their own meters; listening is enough.
                .AddMeter("Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Server.Kestrel", "System.Net.Http", "System.Runtime"))
            // Sends the rendered message along with the template, so the backend shows the actual text.
            .WithLogging(configureBuilder: null, configureOptions: options => options.IncludeFormattedMessage = true);

        // OTEL_EXPORTER_OTLP_ENDPOINT is the standard variable every OpenTelemetry SDK reads (set in compose.yaml and
        // launchSettings.json). Without it nothing is exported, instead of retrying a collector that isn't there.
        // OTLP is vendor-neutral: the Aspire Dashboard, Grafana, Elastic and Azure Monitor all accept it.
        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            services.AddOpenTelemetry().UseOtlpExporter();
        }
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