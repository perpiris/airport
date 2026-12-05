# Airport

ASP.NET Core API on .NET 10 with SQL Server, Identity and OpenTelemetry.

## Run

```bash
docker compose up --build
```

| What | URL |
|---|---|
| API | http://localhost:5001 |
| Swagger UI | http://localhost:5001/swagger |
| OpenAPI document | http://localhost:5001/openapi/v1.json |
| Health (app only) | http://localhost:5001/health/live |
| Health (app + database) | http://localhost:5001/health/ready |
| Aspire Dashboard (logs, traces, metrics) | http://localhost:18888 |

Stop with `docker compose down`, or `docker compose down -v` to also delete the database.

## Run from the IDE

Start the dependencies with `docker compose up -d sqlserver sqlserver-init aspire-dashboard`, set the connection string once in user secrets (password from `compose.yaml`), then run the `http` profile:

```bash
dotnet user-secrets set "ConnectionStrings:Airport" "Server=localhost,1433;Database=Airport;User Id=sa;Password=<password>;Encrypt=True;TrustServerCertificate=True" --project src/Airport.Api
```
