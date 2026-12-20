---
paths:
  - "backend/**"
---

# Backend rules

- Errors go through one central handler that returns RFC 9457 Problem Details with a correlation id; validation errors list each field (ARC-2). Don't return ad hoc error bodies from endpoints.
- Endpoints stay thin: map the request, call an Application use case, map the result. A business rule in an endpoint can't be unit tested (ARC-1, TEST-1).
- Each BR rule gets a unit test named after it, e.g. `BR3_ItemNamesAreUniquePerHousehold...`, so coverage of the rule list is easy to check (TEST-1).
- Integration tests use Testcontainers PostgreSQL, not the in-memory provider, because household filters and unique indexes must behave like production (TEST-2).
- EF Core migrations must stay backward compatible with the running version, since they run during deploy before the new API starts (OPS-4). Add columns as nullable or with defaults; drop in a later release.
- Never log tokens, emails or names; the user id is the only personal data in logs (SEC-10).
- All endpoints except health checks require auth, and authorization checks household membership server side (SEC-1, SEC-2).
