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
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Airport API"));
        }

        app.UseSerilogRequestLogging();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}