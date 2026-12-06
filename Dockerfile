FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY Nebula.slnx ./
COPY src/Nebula.Domain/Nebula.Domain.csproj src/Nebula.Domain/
COPY src/Nebula.Application/Nebula.Application.csproj src/Nebula.Application/
COPY src/Nebula.Infrastructure/Nebula.Infrastructure.csproj src/Nebula.Infrastructure/
COPY src/Nebula.Api/Nebula.Api.csproj src/Nebula.Api/
RUN dotnet restore src/Nebula.Api/Nebula.Api.csproj

COPY src/ src/
RUN dotnet publish src/Nebula.Api/Nebula.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0 \
    ConnectionStrings__Default="Data Source=/data/nebula.db"

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /data \
    && chown -R $APP_UID /data

USER $APP_UID
COPY --from=build /app .
VOLUME ["/data"]
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1
ENTRYPOINT ["sh", "-c", "exec dotnet Nebula.Api.dll --urls http://+:${PORT:-8080}"]
