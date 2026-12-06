# ==============================================================================
# Multi-stage Dockerfile for Vidyalaya (.NET 10 LTS)
# Serves both API and Worker roles via App__Role environment variable (ADR-1)
# ==============================================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy CPM and build configuration files first for Docker layer caching
COPY Directory.Build.props Directory.Packages.props nuget.config ./

# Copy solution & build configuration files
COPY Directory.Build.props Directory.Packages.props nuget.config Vidyalaya.sln ./
COPY src/ src/

# Restore & publish API and Worker
RUN dotnet restore src/Host.Api/Host.Api.csproj && \
    dotnet restore src/Host.Worker/Host.Worker.csproj && \
    dotnet publish src/Host.Api/Host.Api.csproj -c Release -o /app/api --no-restore && \
    dotnet publish src/Host.Worker/Host.Worker.csproj -c Release -o /app/worker --no-restore

# ==============================================================================
# Runtime Stage
# ==============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install fontconfig and fonts for QuestPDF report card rendering (English & Hindi)
RUN apt-get update && apt-get install -y --no-install-recommends \
    fontconfig \
    fonts-noto \
    fonts-noto-cjk \
    fonts-noto-extra \
    curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/api ./api
COPY --from=build /app/worker ./worker

# Entrypoint script selecting role based on App__Role environment variable
COPY entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh && \
    mkdir -p /var/lib/vidyalaya/uploads && \
    chown -R $APP_UID:$APP_UID /app /var/lib/vidyalaya/uploads

USER $APP_UID

ENV ASPNETCORE_URLS=http://+:8080
ENV App__Role=api
ENV Storage__LocalUploadsPath=/var/lib/vidyalaya/uploads
EXPOSE 8080

ENTRYPOINT ["/app/entrypoint.sh"]
