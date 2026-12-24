---
paths:
  - "backend/**"
---

# Backend rules

- Errors go through one `GlobalExceptionHandler` (`IExceptionHandler`) that returns RFC 9457 Problem Details with a correlation id; validation errors list each field (ARC-2). Don't return ad hoc error bodies from endpoints.
- Endpoints stay thin: map the request, call an Application use case, map the result. A business rule in an endpoint can't be unit tested (ARC-1, TEST-1).
- Name unit tests `{what is tested}_{case}_{expected result}`, without requirement ids. Mark the Arrange, Act and Assert parts with comments, don't branch in a test, and give each tested method its own region, named after the method, so the tests of a service with several methods stay apart.
- Each BR rule gets a unit test with its id as a trait, e.g. `[Trait("Requirement", "BR-3")]`, so coverage of the rule list is easy to check (TEST-1).
- Application is organized in feature slices, `Features/<Feature>/<UseCase>/`, with one type per file and the file named after the type. Handlers are injected through `IQueryHandler<,>` or its command counterpart.
- Settings from `appsettings.json` bind to a class with DataAnnotations and `ValidateOnStart`, injected as `IOptions<T>`. The class lives in the layer that reads it.
- Validate request input with FluentValidation validators in Application, next to the use case, not with DataAnnotations (ARC-2, SEC-6).
- Write unit tests only, with xUnit and NSubstitute for test doubles. Integration tests are out of scope for now (TEST-2). Don't use the EF in-memory provider as a stand-in: it ignores unique indexes, so it proves nothing about production.
- EF Core migrations must stay backward compatible with the running version, since they run during deploy before the new API starts (OPS-4). Add columns as nullable or with defaults; drop in a later release.
- Name EF Core migrations in PascalCase, starting with an action verb: `CreateHouseholds`, `AddArchivedAtToDishes`, not `Initial` or `Households`.
- Never log tokens, emails or names; the user id is the only personal data in logs (SEC-10).
- All endpoints except health checks require auth (`GET /api/hello` is anonymous in phase 1 only and deleted in phase 2), and authorization checks household membership server side (SEC-1, SEC-2).
