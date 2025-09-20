# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file
COPY NetTrader.sln ./

# Copy project files
COPY DataCollectorService/DataCollectorService.csproj ./DataCollectorService/

# Restore dependencies
RUN dotnet restore DataCollectorService/DataCollectorService.csproj

# Copy source code
COPY DataCollectorService/ ./DataCollectorService/

# Build application
WORKDIR /src/DataCollectorService
RUN dotnet build -c Release --no-restore

# Publish application
RUN dotnet publish -c Release --no-build -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Create non-root user
RUN groupadd -r datacollector && useradd -r -g datacollector datacollector
RUN chown -R datacollector:datacollector /app
USER datacollector

# Copy published app
COPY --from=build --chown=datacollector:datacollector /app/publish ./

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Entry point
ENTRYPOINT ["dotnet", "DataCollectorService.dll"]