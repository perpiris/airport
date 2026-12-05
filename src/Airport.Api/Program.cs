using System.Globalization;
using Airport.Api.Extensions;
using Airport.Application;
using Airport.Domain;
using Airport.Infrastructure;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.Services
        .AddDomain()
        .AddApplication()
        .AddInfrastructure(builder.Configuration)
        .AddApi(builder.Configuration, builder.Environment);

    WebApplication app = builder.Build();

    await app.ApplyMigrationsInDevelopmentAsync();
    app.UseApi();

    app.Run();
    return 0;
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Airport API terminated unexpectedly");
    return -1; // A non-zero exit code marks the process as crashed, e.g. for Docker's on-failure restart policy
}
finally
{
    Log.CloseAndFlush();
}