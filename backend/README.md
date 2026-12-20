# Backend

ASP.NET Core Web API on the current .NET LTS, layered per ARC-1.

- `src/MealScheme.Api` - endpoints, auth, Problem Details, OpenAPI
- `src/MealScheme.Application` - use cases, validation, DTOs
- `src/MealScheme.Domain` - entities and business rules (BR-*)
- `src/MealScheme.Infrastructure` - EF Core, PostgreSQL, migrations
- `tests/` - unit tests per layer and API integration tests (Testcontainers)
- `Dockerfile` - API image (OPS-2)
