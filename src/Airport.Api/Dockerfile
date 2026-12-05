# Build context is the repository root (see compose.yaml):
#   docker build -f src/Airport.Api/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, using only the files restore needs, so this layer stays cached
# until a project file or package version changes.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Airport.Api/Airport.Api.csproj src/Airport.Api/
COPY src/Airport.Application/Airport.Application.csproj src/Airport.Application/
COPY src/Airport.Domain/Airport.Domain.csproj src/Airport.Domain/
COPY src/Airport.Infrastructure/Airport.Infrastructure.csproj src/Airport.Infrastructure/
RUN dotnet restore src/Airport.Api/Airport.Api.csproj

COPY src/ src/
RUN dotnet publish src/Airport.Api/Airport.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Outside Development the API writes rolling log files to /app/logs.
# /app belongs to root, so create the folder for the non-root user.
RUN mkdir -p /app/logs && chown app:app /app/logs

# The base image listens on 8080 and provides a non-root "app" user.
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Airport.Api.dll"]
