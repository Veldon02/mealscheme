# 01 Backend walking skeleton

Delivery phase 1 (walking skeleton), backend part only. It ends with the API, its tests and its Docker image running locally under Docker Compose. Terraform, CI/CD workflows and the frontend each get their own spec.

## Requirements

- **ARC-1**: four layers with one-way references (Domain ← Application ← Infrastructure ← Api), checked by tests.
- **ARC-2**: one central error handler that returns RFC 9457 Problem Details with a correlation id. Validation errors list each field.
- **ARC-3**: an OpenAPI document generated at build time. Served with a Scalar UI in Development only.
- **ARC-7**: `dotnet format` and analyzers enforced, and the build treats warnings as errors (`scripts/check.sh`).
- **OPS-2**: the API Docker image, plus Compose running `db`, `migrate` and `api`.
- **OPS-4**: EF Core migrations shipped as a migration bundle that runs as its own step, never from API startup.
- **OPS-5**: structured logs through Serilog, and request traces, database traces and errors through OpenTelemetry. All of it goes to Application Insights when a connection string is set.
- **OPS-6**: liveness and readiness health checks.
- **SEC-1**: everything except the health checks and, in phase 1 only, `GET /api/hello` is closed. There is no auth yet, so a unit test pins the list of mapped endpoints.
- **SEC-4**: HSTS behind the TLS-terminating proxy, and CORS limited to configured origins.
- **SEC-5**: no secrets in the repo. Connection strings come from the environment.
- **SEC-7**: security headers on every response.
- **SEC-9**: NuGet audit at level high, so a known high or critical vulnerability fails the build.
- **SEC-10**: request logs carry no headers, bodies, tokens or cookies.

## Behaviour

| Request | Response |
| --- | --- |
| `GET /health/live` | `200 Healthy`. No dependencies are checked, so it works with the database down. All platform probes use this one. |
| `GET /health/ready` | `200 Healthy` when Postgres accepts a connection, otherwise `503 Unhealthy`, also when the connection string is missing. Used by people and by the post-deploy check, never as a platform probe: polling it would keep Neon awake and use up its free compute. |
| `GET /api/hello` | `200 {"message":"Hello from meal-scheme","version":"<informational version>"}`. Anonymous in phase 1 only and deleted in phase 2 (SEC-1 exception). Reads no database data. |
| `GET /openapi/v1.json`, `GET /scalar` | Development: the document and the Scalar UI. Any other environment: `404` Problem Details. |
| Unknown route | `404` Problem Details. |
| Wrong method | `405` Problem Details. |
| Unhandled exception | `500` Problem Details with title "An unexpected error occurred.", no exception message or stack trace, logged at Error with the correlation id. |
| Malformed JSON or oversized body | Problem Details with the status ASP.NET Core assigns (`400`, `413`), the same in every environment. |
| FluentValidation `ValidationException` | `400` validation Problem Details: title "One or more validation errors occurred." and `errors: { "<field>": ["<message>"] }`, with camelCase field names matching the JSON. No phase 1 endpoint takes input, so only unit tests exercise this until phase 2. |

Every Problem Details body has `type`, `title`, `status`, `instance` and `correlationId`. `correlationId` is the W3C trace id of the request (it follows an incoming `traceparent`). The same value is in the `X-Correlation-Id` response header on every response, success included, and in every log event of the request.

Every response, errors included, carries: `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `X-Frame-Options: DENY`, and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. The Scalar page in Development gets a relaxed CSP. No `Server` header is sent.

Outside Development, HTTPS requests (as reported by `X-Forwarded-Proto`) get `Strict-Transport-Security: max-age=31536000; includeSubDomains`. The app does no HTTP→HTTPS redirect itself: the hosting ingress refuses plain HTTP (Terraform spec), and health probes reach the container over HTTP.

CORS allows only the origins in `Cors:AllowedOrigins`. The list is empty by default, which means no cross-origin access.

## Design

**Solution.** `backend/MealScheme.slnx` on .NET 10, with minimal APIs. `backend/Directory.Build.props` sets Nullable, ImplicitUsings, `AnalysisLevel=latest-recommended`, `NuGetAuditMode=all` and `NuGetAuditLevel=high`. `backend/Directory.Packages.props` holds central package versions. Project references follow ARC-1 exactly, and test projects reference what they test.

**Domain.** Empty apart from the project itself. No entities yet.

**Application.**
- Input validation uses FluentValidation: one `AbstractValidator<T>` per command or query that takes input, next to its handler. The handler calls `ValidateAndThrowAsync` first, and FluentValidation's own `ValidationException` is the one way invalid input is reported (ARC-2, SEC-6). No DataAnnotations, and not the deprecated `FluentValidation.AspNetCore` auto-validation. Phase 1 adds the package and registration but no validators, because nothing takes input yet.
- `GetHello` query handler that returns message and version. The version comes from an `IAppVersion` abstraction. This proves the Api → Application → Infrastructure wiring without a database.
- `AddApplication()` DI extension, which registers the handlers and calls `AddValidatorsFromAssembly`.

**Infrastructure.**
- `MealSchemeDbContext` (Npgsql, snake_case naming) with no entity sets yet.
- First migration `InitializeDatabase`, which has no tables to create, so applying it creates only the EF history table. Migration names are PascalCase and start with an action verb, e.g. `CreateHouseholds`, `AddArchivedAtToDishes`. EF adds the timestamp prefix to the file name.
- `AppVersion`, read from the assembly's informational version. Docker sets it with build arg `APP_VERSION` and defaults to `0.0.0-local`.
- Readiness health check on the DbContext.
- `AddInfrastructure(configuration)`, which reads `ConnectionStrings:MealScheme` from the environment. `appsettings*.json` holds no connection string (SEC-5). A missing connection string is not an error at registration or startup (no `ValidateOnStart`), because that would break the OpenAPI build step. It shows up as `503` from `/health/ready`.

**Api.**
- Logs: Serilog through `Serilog.AspNetCore`, writing compact JSON to the console. Events are enriched with `CorrelationId`. Request logging records method, route pattern, status and elapsed time, never the actual path, headers, query strings or bodies. Serilog adds the actual path by default, so both the message template and its properties are overridden. `Microsoft.AspNetCore` is set to Warning, because its own request log lines include the query string (SEC-10).
- Traces and Application Insights: when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, `Azure.Monitor.OpenTelemetry.AspNetCore` exports requests, errors and logs, and `Npgsql.OpenTelemetry` adds database calls. Serilog passes its events on with `writeToProviders: true`, and the default logging providers are cleared so the console doesn't get every line twice. `Serilog.Sinks.ApplicationInsights` is not used: it sends no request or database traces, and it needs the Application Insights SDK below 3.0. Without the connection string, nothing is exported and the app runs normally.
- Middleware order: forwarded headers (proxy list cleared, enabled by `ReverseProxy:Enabled`), correlation id header, security headers, Serilog request logging, global exception handler, status code pages, HSTS outside Development, CORS, endpoints.
- All exceptions go through one `GlobalExceptionHandler : IExceptionHandler`, registered with `AddExceptionHandler<GlobalExceptionHandler>()` and `UseExceptionHandler()`. It maps FluentValidation's `ValidationException` to 400, `BadHttpRequestException` to its own `StatusCode`, and everything else to 500. It logs only the 500s at Error, and writes the body through `IProblemDetailsService`. Endpoints and handlers have no try/catch that builds an error response. `AddProblemDetails` with `CustomizeProblemDetails` adds `correlationId` and `instance` (the request path without the query string) to every body, including the 404 and 405 ones from status code pages.
- The correlation id and security headers are set in `Response.OnStarting`, because `UseExceptionHandler()` clears headers that were already set, and error responses need them too.
- One method, `ApiApplication.Build(args)`, registers all services, middleware and endpoints and returns the `WebApplication`. `Program.cs` only calls it and then `Run()`, so the tests inspect the app that ships and an endpoint can't be added out of their sight.
- Endpoints: `/health/live` and `/health/ready` (health checks filtered by tag), and `/api/hello`, which maps to the `GetHello` handler and nothing else.
- OpenAPI: `Microsoft.AspNetCore.OpenApi` plus `Microsoft.Extensions.ApiDescription.Server`, which writes `MealScheme.Api.json` for later client generation. `OpenApiDocumentsDirectory` points it at the build output, because the default is `obj/`. The build does this by starting the app as Production with no configuration, so `AddOpenApi()` is called in every environment, and startup must work without a connection string. Only `MapOpenApi()` and `MapScalarApiReference()` are limited to Development.
- Kestrel listens on 8080 with `AddServerHeader = false`.

**Docker.** `backend/Dockerfile` is multi-stage. `dotnet ef` doesn't come with the .NET SDK, so `backend/dotnet-tools.json` pins `dotnet-ef` to the same version as the EF Core packages, for Docker and for local use. A `build` stage restores the packages, runs `dotnet tool restore`, publishes, and runs `dotnet ef migrations bundle --self-contained` with Infrastructure as the project and Api as the startup project. No `IDesignTimeDbContextFactory` is needed, because the app starts without a connection string. Two final targets:
- `api`: `mcr.microsoft.com/dotnet/aspnet:10.0` running as the non-root `app` user on port 8080.
- `migrator`: runtime-deps image that runs `efbundle` as a non-root user. The bundle reads `ConnectionStrings__MealScheme` from the environment itself, so the password never appears on the command line (SEC-5).

**Compose.**
- `db`: `postgres:18.7`, the version of the Neon project, with a `pg_isready` healthcheck.
- `migrate`: target `migrator`. Depends on `db` being healthy and runs once.
- `api`: target `api`. Depends on `migrate` completing successfully. Port `8080:8080`, `ASPNETCORE_ENVIRONMENT=Development`.

The connection string is built from the existing `POSTGRES_*` variables in `.env`, and `.env.example` gains nothing secret.

**Migrations (OPS-4).** The API never calls `Migrate()`. Compose runs the bundle as the `migrate` step. The deploy pipeline spec will run the same `migrator` image before rolling out the API.

**Cost.** No Azure resources are created here. Application Insights ingestion later stays within the free monthly allowance.

## Acceptance tests

Unit tests only: integration tests are out of scope for now (TEST-2). Tests use xUnit v3 with built-in `Assert`, and NSubstitute (plus `NSubstitute.Analyzers.CSharp`) for test doubles. No test starts a server, a container or a database.

**`MealScheme.Application.UnitTests`**
- `Hello_ReturnsMessageAndVersion` (`IAppVersion` substituted)

**`MealScheme.Api.UnitTests`** (new project)
- `ARC1_DomainReferencesNoOtherLayer`, `ARC1_ApplicationReferencesOnlyDomain`, `ARC1_InfrastructureDoesNotReferenceApi`
- `ARC2_UnhandledException_MapsTo500WithoutExceptionDetails`
- `ARC2_UnhandledException_IsLoggedAtError` (`ILogger` substituted)
- `ARC2_ValidationException_MapsTo400WithCamelCaseFieldErrors`
- `ARC2_BadHttpRequestException_KeepsItsStatusCode` (400 and 413)
- `ARC2_ProblemDetails_CarryInstanceAndTheTraceIdAsCorrelationId`
- `ARC2_CorrelationIdHeader_IsTheTraceId`
- `ARC3_OpenApiAndScalar_AreMappedOnlyInDevelopment`
- `SEC1_MappedEndpointsInProduction_AreOnlyHealthAndHello`
- `SEC7_SecurityHeaders_AreSet`

`GlobalExceptionHandler` and the middleware are tested against a `DefaultHttpContext`. The header tests give it a response feature that runs the `OnStarting` callbacks. The endpoint tests call `ApiApplication.Build` for the environment under test, without starting the app, and read its endpoint data sources.

`MealScheme.Domain.UnitTests` is created empty of tests, ready for the BR rules. `MealScheme.Api.IntegrationTests` stays an unscaffolded folder.

**Checked by hand through `/verify-app`**, because no automated test covers them now:
- `bash scripts/check.sh` passes, with format, `-warnaserror` and the NuGet audit (ARC-7, SEC-9), and the build writes the OpenAPI file (ARC-3).
- `dotnet ef migrations has-pending-model-changes` reports none, and `docker compose up --build` runs `migrate` to completion on an empty database before `api` starts (OPS-2, OPS-4).
- `/health/live` and `/health/ready` return 200. After `docker compose stop db`, live still returns 200 and ready returns 503. The API also starts without a connection string, with ready at 503 (OPS-6).
- An unknown route returns 404 and a `POST` to `/api/hello` returns 405, both as Problem Details whose `correlationId` equals the `X-Correlation-Id` header and follows a `traceparent` sent with the request (ARC-2). Both carry the security headers (SEC-7).
- With the API run as Production, `ReverseProxy:Enabled` on and one allowed origin set: OpenAPI and Scalar return 404 (ARC-3), `X-Forwarded-Proto: https` with a non-localhost `Host` gets HSTS, and only the allowed origin gets CORS headers (SEC-4).
- The API starts and serves requests with a made-up `APPLICATIONINSIGHTS_CONNECTION_STRING` (OPS-5). There is no Application Insights resource yet, so the infra spec checks that requests and database calls really arrive as traces.
- After a request with made-up `Authorization`, `Cookie` and query string values, none of them appears in `docker compose logs api` (SEC-10).

## Out of scope

- Integration tests, Testcontainers and `WebApplicationFactory` (TEST-2, out of scope for now).
- Frontend and the hello page itself (needs the framework ADR first).
- Terraform, Azure resources, Key Vault wiring, ingress HTTPS-only setting, Application Insights resource (separate infra spec).
- GitHub Actions PR and deploy workflows (separate CI/CD spec). They will call `scripts/check.sh` and the `migrator` image.
- Authentication, users, households and any tables (phase 2), and rate limiting (SEC-8, phase 5).
