# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files for caching restore layer
COPY apps/api/Taklifnoma.slnx ./apps/api/
COPY apps/api/Directory.Build.props ./apps/api/
COPY apps/api/Directory.Packages.props ./apps/api/
COPY apps/api/src/Taklifnoma.Domain/Taklifnoma.Domain.csproj ./apps/api/src/Taklifnoma.Domain/
COPY apps/api/src/Taklifnoma.Application/Taklifnoma.Application.csproj ./apps/api/src/Taklifnoma.Application/
COPY apps/api/src/Taklifnoma.Infrastructure/Taklifnoma.Infrastructure.csproj ./apps/api/src/Taklifnoma.Infrastructure/
COPY apps/api/src/Taklifnoma.Api/Taklifnoma.Api.csproj ./apps/api/src/Taklifnoma.Api/

RUN dotnet restore apps/api/src/Taklifnoma.Api/Taklifnoma.Api.csproj

# Copy embedded schemas from kit and source code
COPY packages/kit/schema ./packages/kit/schema
COPY apps/api/src ./apps/api/src

RUN dotnet publish apps/api/src/Taklifnoma.Api/Taklifnoma.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install ffmpeg and curl for audio transcoding and health checks
RUN apt-get update && \
    apt-get install -y --no-install-recommends ffmpeg curl && \
    rm -rf /var/lib/apt/lists/*

# Run as non-root user (app, uid 10001)
RUN usermod -u 10001 app && groupmod -g 10001 app && \
    mkdir -p /var/lib/taklifnoma/media /app && \
    chown -R app:app /var/lib/taklifnoma /app

USER app

COPY --from=build --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "Taklifnoma.Api.dll"]
