# Backend

ASP.NET Core Web API on the current .NET LTS, layered per ARC-1.

- `src/MealScheme.Api` - endpoints, auth, Problem Details, OpenAPI
- `src/MealScheme.Application` - use cases, validation, DTOs
- `src/MealScheme.Domain` - entities and business rules (BR-*)
- `src/MealScheme.Infrastructure` - EF Core, PostgreSQL, migrations
- `tests/` - unit tests per layer. Integration tests are out of scope for now (TEST-2)
- `Dockerfile` - `api` and `migrator` images (OPS-2, OPS-4)

## Configuration

Set through environment variables. None of them is needed for the API to start.

| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__MealScheme` | PostgreSQL connection string. Without it, `/health/ready` returns 503 |
| `Cors__AllowedOrigins__0`, `__1`, ... | Origins allowed to call the API. None by default (SEC-4) |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` when hosted behind a proxy that ends TLS, such as Azure, so the app sees requests as HTTPS. Built into ASP.NET Core. It trusts any sender, so set it only where the proxy is the only way in |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Turns on export to Application Insights (OPS-5) |

## Migrations

Run from `backend/`, after `dotnet tool restore`:

```bash
dotnet ef migrations add <Name> --project src/MealScheme.Infrastructure --startup-project src/MealScheme.Api --output-dir Persistence/Migrations
dotnet format whitespace . --folder --include-generated --exclude '**/obj/**' '**/bin/**'
```

The second command converts the files EF Core generates to UTF-8 without a BOM and LF line endings, as `.editorconfig` asks. A plain `dotnet format` skips generated files. `scripts/check.sh` fails if this is forgotten.

The API never applies migrations. The `migrate` step in Compose does, and so will the deploy pipeline.
