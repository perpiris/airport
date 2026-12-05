using Airport.Infrastructure;
using Airport.Infrastructure.Identity;
using Airport.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Airport.Api.Extensions;

/// <summary>
/// Configures the HTTP request pipeline of the API.
/// </summary>
public static class WebApplicationExtensions
{
    public static WebApplication UseApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Airport API"));
        }

        app.UseSerilogRequestLogging();
        app.UseExceptionHandler();
        app.UseStatusCodePages(); // empty 4xx/5xx responses get a ProblemDetails body
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapAuthEndpoints();

        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(DependencyInjection.ReadyHealthCheckTag)
        }).AllowAnonymous();

        return app;
    }

    private static void MapAuthEndpoints(this WebApplication app)
    {
        IEndpointConventionBuilder identityEndpoints = app.MapGroup("/api/auth")
            .WithTags("Auth")
            .MapIdentityApi<ApplicationUser>();

        identityEndpoints.Add(endpoint =>
        {
            if (endpoint is RouteEndpointBuilder { RoutePattern.RawText: { } pattern }
                && !pattern.Contains("/manage", StringComparison.Ordinal))
            {
                endpoint.Metadata.Add(new AllowAnonymousAttribute());
            }
        });
    }

    public static async Task ApplyMigrationsInDevelopmentAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        AirportDbContext dbContext = scope.ServiceProvider.GetRequiredService<AirportDbContext>();
        await dbContext.Database.MigrateAsync(app.Lifetime.ApplicationStopping);
    }
}