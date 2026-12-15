# ==============================================================================
# Stage 1: Build & Publish (.NET 9 SDK)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first to maximize Docker layer caching for NuGet restore
COPY src/StudentSystem.Domain/StudentSystem.Domain.csproj src/StudentSystem.Domain/
COPY src/StudentSystem.Application/StudentSystem.Application.csproj src/StudentSystem.Application/
COPY src/StudentSystem.Infrastructure/StudentSystem.Infrastructure.csproj src/StudentSystem.Infrastructure/
COPY src/StudentSystem.Api/StudentSystem.Api.csproj src/StudentSystem.Api/

RUN dotnet restore src/StudentSystem.Api/StudentSystem.Api.csproj

# Copy full source and publish Release build
COPY src/ src/
RUN dotnet publish src/StudentSystem.Api/StudentSystem.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

# ==============================================================================
# Stage 2: Minimal Runtime (ASP.NET Core 9.0, non-root)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "StudentSystem.Api.dll"]
