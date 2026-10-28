# ==============================================================================
# Multi-stage Dockerfile for Vidyalaya (.NET 10 LTS)
# Serves both API and Worker roles via App__Role environment variable (ADR-1)
# ==============================================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy CPM and build configuration files first for Docker layer caching
COPY Directory.Build.props Directory.Packages.props nuget.config ./

# Copy project files
COPY src/SharedKernel/SharedKernel.csproj src/SharedKernel/
COPY src/Host.Api/Host.Api.csproj src/Host.Api/
COPY src/Host.Worker/Host.Worker.csproj src/Host.Worker/

# Restore dependencies
RUN dotnet restore src/Host.Api/Host.Api.csproj
RUN dotnet restore src/Host.Worker/Host.Worker.csproj

# Copy the rest of the source code
COPY src/SharedKernel/ src/SharedKernel/
COPY src/Host.Api/ src/Host.Api/
COPY src/Host.Worker/ src/Host.Worker/

# Publish Host.Api
RUN dotnet publish src/Host.Api/Host.Api.csproj -c Release -o /app/api --no-restore

# Publish Host.Worker
RUN dotnet publish src/Host.Worker/Host.Worker.csproj -c Release -o /app/worker --no-restore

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
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/api ./api
COPY --from=build /app/worker ./worker

# Entrypoint script selecting role based on App__Role environment variable
COPY entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh

ENV ASPNETCORE_URLS=http://+:8080
ENV App__Role=api
EXPOSE 8080

ENTRYPOINT ["/app/entrypoint.sh"]
