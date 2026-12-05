using Airport.Api.Extensions;
using Airport.Application;
using Airport.Domain;
using Airport.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddDomain()
    .AddApplication()
    .AddInfrastructure()
    .AddApi();

WebApplication app = builder.Build();

app.UseApi();

app.Run();