# API and migrator images (OPS-2, OPS-4). Build context: backend/.
# The final images are Ubuntu Chiseled: no shell, no package manager and no culture or time zone data. An app that
# needs those last two can switch to the -extra tags.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore first, so code changes don't invalidate the package layers.
COPY Directory.Build.props Directory.Packages.props dotnet-tools.json ./
COPY src/MealScheme.Domain/*.csproj src/MealScheme.Domain/
COPY src/MealScheme.Application/*.csproj src/MealScheme.Application/
COPY src/MealScheme.Infrastructure/*.csproj src/MealScheme.Infrastructure/
COPY src/MealScheme.Api/*.csproj src/MealScheme.Api/
RUN --mount=type=cache,target=/root/.local/share/NuGet/http-cache \
    dotnet tool restore && dotnet restore src/MealScheme.Api

COPY src/ src/

FROM build AS publish-api
ARG APP_VERSION=0.0.0-local
RUN dotnet publish src/MealScheme.Api --configuration Release --no-restore --output /out/api \
    -p:InformationalVersion="$APP_VERSION" -p:UseAppHost=false

FROM build AS bundle-migrations
# Downloads the runtime for --self-contained. The cache saves doing that after every code change.
RUN --mount=type=cache,target=/root/.local/share/NuGet/http-cache \
    mkdir -p /out && dotnet ef migrations bundle --self-contained --configuration Release \
    --project src/MealScheme.Infrastructure --startup-project src/MealScheme.Api --output /out/efbundle

# Applies the migrations and exits. Reads ConnectionStrings__MealScheme from the environment itself, so the
# password is never on the command line (SEC-5).
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS migrator
WORKDIR /app
COPY --from=bundle-migrations /out/efbundle ./
USER $APP_UID
ENTRYPOINT ["./efbundle"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS api
WORKDIR /app
COPY --from=publish-api /out/api ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "MealScheme.Api.dll"]
