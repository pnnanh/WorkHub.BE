# ============================================
# WorkHub Backend - Multi-stage Dockerfile
# ============================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy solution file and all source code
COPY . .

# Restore dependencies
RUN dotnet restore "WorkHub.BE.sln"

# Build
RUN dotnet build "WorkHub.BE.sln" -c Release --no-restore

# Publish
RUN dotnet publish "src/WebApi/WebApi.csproj" -c Release --no-build -o /app/webapi
RUN dotnet publish "src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj" -c Release --no-build -o /app/outbox-worker

# ============================================
# Runtime - WebApi
# ============================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-webapi

WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/webapi .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000

EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:5000/health || exit 1

ENTRYPOINT ["dotnet", "WebApi.dll"]

# ============================================
# Runtime - OutboxWorker
# ============================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-outbox-worker

WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/outbox-worker .

ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "WorkHub.OutboxWorker.dll"]
