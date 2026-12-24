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
| Malformed or missing input, oversized body, body that isn't JSON | Problem Details with the status ASP.NET Core assigns (`400`, `413`, `415`), the same in every environment. `title` and `detail` are fixed texts for that status, never the exception message. A wrong `Content-Type` gets only the standard title, because routing rejects it without an exception. |
| FluentValidation `ValidationException` | `400` validation Problem Details: title "One or more validation errors occurred." and `errors: { "<field>": ["<message>"] }`, with camelCase field names matching the JSON. No phase 1 endpoint takes input, so only unit tests exercise this until phase 2. |

Every Problem Details body has `type`, `title`, `status`, `instance` and `correlationId`. `correlationId` is the W3C trace id of the request (it follows an incoming `traceparent`). The same value is in the `X-Correlation-Id` response header on every response, success included, and in every log event of the request.

Every response, errors included, carries: `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `X-Frame-Options: DENY`, and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. The Scalar page in Development gets a relaxed CSP.

In Production, every response to an HTTPS request, errors included, carries `Strict-Transport-Security: max-age=31536000; includeSubDomains`. Azure ends TLS in front of the container, so there the app knows a request was HTTPS only from `X-Forwarded-Proto`. It trusts that header when `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, a switch built into ASP.NET Core that the infra spec must set on the hosting resource. The app does no HTTP→HTTPS redirect itself: the hosting ingress refuses plain HTTP (Terraform spec), and health probes reach the container over HTTP.

CORS allows only the origins in `Cors:AllowedOrigins`. The list is empty by default, which means no cross-origin access.

## Design

**Solution.** `backend/MealScheme.slnx` on .NET 10, with minimal APIs. `backend/Directory.Build.props` sets Nullable, ImplicitUsings, `AnalysisLevel=latest-recommended`, `NuGetAuditMode=all` and `NuGetAuditLevel=high`. `backend/Directory.Packages.props` holds central package versions. Project references follow ARC-1 exactly, and test projects reference what they test.

**Domain.** Empty apart from the project itself. No entities yet.

**Application.**
- Input validation uses FluentValidation: one `AbstractValidator<T>` per command or query that takes input, next to its handler. The handler calls `ValidateAndThrowAsync` first, and FluentValidation's own `ValidationException` is the one way invalid input is reported (ARC-2, SEC-6). No DataAnnotations, and not the deprecated `FluentValidation.AspNetCore` auto-validation. Phase 1 adds the package and registration but no validators, because nothing takes input yet.
- Feature slices: `Features/<Feature>/<UseCase>/` holds the query or command, its handler, result and validator. One type per file, named after the type.
- Handlers implement `IQueryHandler<TQuery, TResult>` and are injected through it. `ICommandHandler` is added with the first command, in phase 2.
- `GetHello` query handler that returns message and version. The version comes from an `IAppVersion` abstraction. This proves the Api → Application → Infrastructure wiring without a database.
- `AddApplication()` DI extension, which registers the handlers by their interface and calls `AddValidatorsFromAssembly`.

**Infrastructure.**
- `MealSchemeDbContext` (Npgsql, snake_case naming) with no entity sets yet.
- First migration `InitializeDatabase`, which has no tables to create, so applying it creates only the EF history table. Migration names are PascalCase and start with an action verb, e.g. `CreateHouseholds`, `AddArchivedAtToDishes`. EF adds the timestamp prefix to the file name.
- `AppVersion`, read from the assembly's informational version. Docker sets it with build arg `APP_VERSION` and defaults to `0.0.0-local`.
- Readiness health check on the DbContext.
- `AddInfrastructure(configuration)`, which reads `ConnectionStrings:MealScheme` from the environment. `appsettings*.json` holds no connection string (SEC-5). A missing connection string is not an error at registration or startup (no `ValidateOnStart`), because that would break the OpenAPI build step. It shows up as `503` from `/health/ready`.

**Api.**
- Logs: Serilog through `Serilog.AspNetCore`, writing compact JSON to the console. Levels and sinks come from the `Serilog` section of `appsettings.json`, so they change without a code change. What SEC-10 depends on stays in code, where no setting can turn it off: the request log template, the removal of the actual path, and the Warning level of `Microsoft.AspNetCore.Hosting.Diagnostics`. `CorrelationIdMiddleware` adds `CorrelationId` to the events of a request through Serilog's `LogContext`. Request logging records method, route pattern, status and elapsed time, never the actual path, headers, query strings or bodies. Serilog adds the actual path by default, so both the message template and its properties are overridden. The Hosting.Diagnostics level is fixed because its own request log lines include the query string (SEC-10).
- Traces and Application Insights: when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, `Azure.Monitor.OpenTelemetry.AspNetCore` exports requests, errors and logs, and `Npgsql.OpenTelemetry` adds database calls. Serilog passes its events on with `writeToProviders: true`, and the default logging providers are cleared so the console doesn't get every line twice. `Serilog.Sinks.ApplicationInsights` is not used: it sends no request or database traces, and it needs the Application Insights SDK below 3.0. Without the connection string, nothing is exported and the app runs normally.
- Middleware order: correlation id, security headers, Serilog request logging, global exception handler, status code pages, CORS, endpoints.
- All exceptions go through one `GlobalExceptionHandler : IExceptionHandler`, registered with `AddExceptionHandler<GlobalExceptionHandler>()` and `UseExceptionHandler()`. It maps FluentValidation's `ValidationException` to 400, `BadHttpRequestException` to its own `StatusCode`, and everything else to 500. It logs only the 500s at Error, and writes the body through `IProblemDetailsService`. Endpoints and handlers have no try/catch that builds an error response. The 400 for validation is built by `HttpValidationProblemDetails.FromValidationException`, and rejected requests by `ProblemDetails.FromStatusCode`. By default ASP.NET Core throws `BadHttpRequestException` for malformed input only in Development, so `RouteHandlerOptions.ThrowOnBadRequest` turns that on in every environment. Errors that throw no exception, such as 404, 405 and a wrong `Content-Type`, get their body from `UseStatusCodePages()`. `ConfigureProblemDetails` sets `CustomizeProblemDetails`, which adds `correlationId` and `instance` (the request path without the query string) to every body.
- The correlation id and security headers, HSTS included, are set in `Response.OnStarting`, because `UseExceptionHandler()` clears headers that were already set, and error responses need them too. The built-in `UseHsts()` sets its header directly, so `SecurityHeadersMiddleware` sends HSTS instead.
- `Program.cs` composes the app: `AddPresentation()`, `AddApplication()` and `AddInfrastructure()`, then the middleware pipeline and `MapEndpoints()`. `AddPresentation()` holds the Api's own registrations. Endpoints are mapped only in `MapEndpoints()`, because the test that pins the endpoint list can't see one added directly in `Program.cs`.
- A settings class lives in the layer that reads it, and that layer's `Add...` method binds it: `CorsSettings` in Api, and later ones for the database, email or storage in Infrastructure. Custom validation attributes are in `Configuration/ValidationAttributes`.
- Settings from `appsettings.json` bind to classes (`CorsSettings`) that are injected as `IOptions<T>`. DataAnnotations validate them with `ValidateOnStart`, so a bad value stops the app from starting. Two values are read from `IConfiguration` instead: the database connection string, which may be missing (see Infrastructure), and `APPLICATIONINSIGHTS_CONNECTION_STRING`, which decides what gets registered.
- `IRequestContext` is the one source of data about the current request. It has only `CorrelationId` for now. It is scoped, so singletons take it from the request: middleware as an `InvokeAsync` parameter, options callbacks from `HttpContext.RequestServices`.
- Endpoints: `/health/live` and `/health/ready` (health checks filtered by tag), and `/api/hello`, which calls the `GetHello` handler and nothing else.
- OpenAPI: `Microsoft.AspNetCore.OpenApi` plus `Microsoft.Extensions.ApiDescription.Server`, which writes `MealScheme.Api.json` for later client generation. `OpenApiDocumentsDirectory` points it at the build output, because the default is `obj/`. The build does this by starting the app as Production with no configuration, so `AddOpenApi()` is called in every environment, and startup must work without a connection string. Only `MapOpenApi()` and `MapScalarApiReference()` are limited to Development.
- Kestrel listens on 8080, with its default options.

**Docker.** `backend/Dockerfile` is multi-stage. `dotnet ef` doesn't come with the .NET SDK, so `backend/dotnet-tools.json` pins `dotnet-ef` to the same version as the EF Core packages, for Docker and for local use. A `build` stage restores the packages, runs `dotnet tool restore`, publishes, and runs `dotnet ef migrations bundle --self-contained` with Infrastructure as the project and Api as the startup project. No `IDesignTimeDbContextFactory` is needed, because the app starts without a connection string. Two final targets:
- `api`: `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled` running as the non-root `app` user on port 8080.
- `migrator`: `mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled` that runs `efbundle` as a non-root user. The bundle reads `ConnectionStrings__MealScheme` from the environment itself, so the password never appears on the command line (SEC-5).

Ubuntu Chiseled is Microsoft's distroless variant. It is about 40% smaller than the default image, and it has no shell or package manager for an attacker to use. Alpine is slightly larger and uses musl, and the migration bundle, which is built for glibc, doesn't start on it. Two consequences: `docker exec` can't open a shell, and .NET runs in invariant globalization mode without time zone data. That suits the app, which is English only (UX-10) and gets "today" from the browser (BR-11). Names must be sorted in the database, because sorting in memory would go by character code.

**Compose.**
- `db`: `postgres:18.7`, the version of the Neon project, with a `pg_isready` healthcheck.
- `migrate`: target `migrator`. Depends on `db` being healthy and runs once.
- `api`: target `api`. Depends on `migrate` completing successfully. Port `8080:8080`, `ASPNETCORE_ENVIRONMENT=Development`.

The connection string is built from the existing `POSTGRES_*` variables in `.env`, and `.env.example` gains nothing secret.

**Migrations (OPS-4).** The API never calls `Migrate()`. Compose runs the bundle as the `migrate` step. The deploy pipeline spec will run the same `migrator` image before rolling out the API.

**Cost.** No Azure resources are created here. Application Insights ingestion later stays within the free monthly allowance.

## Acceptance tests

Unit tests only: integration tests are out of scope for now (TEST-2). Tests use xUnit v3 with built-in `Assert`, and NSubstitute (plus `NSubstitute.Analyzers.CSharp`) for test doubles. No test starts a server, a container or a database.

Test names follow `{what is tested}_{case}_{expected result}` and carry no requirement ids. The ids are xUnit traits instead, e.g. `[Trait("Requirement", "ARC-2")]`, so `dotnet test backend --filter "Requirement=ARC-2"` lists what covers a requirement. Tests mark their Arrange, Act and Assert parts with comments, assert without branching, and sit in one region per tested method, named after it.

**`MealScheme.Application.UnitTests`**
- `GetHelloHandlerTests`: returns the greeting with the version (`IAppVersion` substituted).

**`MealScheme.Api.UnitTests`** (new project)
- `ArchitectureTests` (ARC-1): Domain references no other layer, Application only Domain, and Infrastructure not Api.
- `EndpointMappingTests` (SEC-1, ARC-3): Production maps exactly the health checks and hello. Development also maps OpenAPI and Scalar.
- `GlobalExceptionHandlerTests` (ARC-2): status and body for unhandled, validation and bad request (400 and 413) exceptions, no exception message in the body, and only unhandled exceptions logged, at Error.
- `HttpValidationProblemDetailsExtensionsTests` (ARC-2): status, title, messages grouped by field, and camelCase field names.
- `ProblemDetailsExtensionsTests` (ARC-2): title and detail of 400, 413 and 415.
- `ConfigureProblemDetailsTests` (ARC-2): correlation id, and instance without the query string.
- `DependencyInjectionTests` (ARC-2): malformed input throws outside Development too.
- `RequestContextTests`, `CorrelationIdMiddlewareTests` (ARC-2): the correlation id is the trace id, the header survives cleared headers, and log events of the request carry it.
- `SecurityHeadersMiddlewareTests` (SEC-4, SEC-7): each header is set and survives cleared headers, only Scalar in Development gets the relaxed CSP, and HSTS is sent only for HTTPS in Production.
- `HttpOriginsAttributeTests`, `DependencyInjectionTests` (SEC-4): only exact origins are accepted, and they reach the CORS policy. Also that each request scope gets its own `IRequestContext`.
- `RemoveRequestPathEnricherTests`, `DependencyInjectionTests` (SEC-10): the actual path is removed, also when Serilog's `LogContext` carries it.

`GlobalExceptionHandler` and the middleware are tested against a `DefaultHttpContext`. The header tests give it a response feature that runs the `OnStarting` callbacks. The endpoint tests build an app from the same `Add...` methods and `MapEndpoints()` as `Program.cs`, without starting it, and read its endpoint data sources.

`MealScheme.Domain.UnitTests` is created empty of tests, ready for the BR rules. `MealScheme.Api.IntegrationTests` stays an unscaffolded folder.

**Checked by hand through `/verify-app`**, because no automated test covers them now:
- `bash scripts/check.sh` passes, with format, `-warnaserror` and the NuGet audit (ARC-7, SEC-9), and the build writes the OpenAPI file (ARC-3).
- `dotnet ef migrations has-pending-model-changes` reports none, and `docker compose up --build` runs `migrate` to completion on an empty database before `api` starts (OPS-2, OPS-4).
- `/health/live` and `/health/ready` return 200. After `docker compose stop db`, live still returns 200 and ready returns 503. The API also starts without a connection string, with ready at 503 (OPS-6).
- An unknown route returns 404 and a `POST` to `/api/hello` returns 405, both as Problem Details whose `correlationId` equals the `X-Correlation-Id` header and follows a `traceparent` sent with the request, also with the API run as Production (ARC-2). Both carry the security headers (SEC-7).
- With the API run as Production, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` and one allowed origin set: OpenAPI and Scalar return 404 (ARC-3), `X-Forwarded-Proto: https` gets HSTS, also on a 404, and only the allowed origin gets CORS headers (SEC-4).
- A wildcard or a trailing slash in `Cors:AllowedOrigins` stops the API from starting (SEC-4).
- With every Serilog level set to Information through environment variables, a made-up query string and the path of an unknown route still don't appear in the logs (SEC-10).
- The API starts and serves requests with a made-up `APPLICATIONINSIGHTS_CONNECTION_STRING` (OPS-5). There is no Application Insights resource yet, so the infra spec checks that requests and database calls really arrive as traces.
- After a request with made-up `Authorization`, `Cookie` and query string values, none of them appears in `docker compose logs api` (SEC-10).

## Out of scope

- Integration tests, Testcontainers and `WebApplicationFactory` (TEST-2, out of scope for now).
- Frontend and the hello page itself (needs the framework ADR first).
- Terraform, Azure resources, Key Vault wiring, ingress HTTPS-only setting, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, Application Insights resource (separate infra spec).
- GitHub Actions PR and deploy workflows (separate CI/CD spec). They will call `scripts/check.sh` and the `migrator` image.
- Authentication, users, households and any tables (phase 2), and rate limiting (SEC-8, phase 5).
