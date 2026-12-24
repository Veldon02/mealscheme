# What counts as important in review

Used by the `reviewer` subagent and by people reviewing PRs. Flag these; skip style, naming and formatting (the formatter and linters own those).

**Blocking**
- One household's data can reach another household's members: a missing household filter, or an authorization check skipped or done only in the UI (SEC-2, ARC-4).
- An endpoint other than the health check that doesn't require authentication (SEC-1). The one exception is `GET /api/hello`, in phase 1 only.
- A business rule (BR-*) enforced only in the frontend, or in an endpoint instead of Domain/Application (ARC-1).
- A secret, token, connection string or `.tfvars` in the diff, or tokens or personal data written to logs (SEC-5, SEC-10).
- A migration that breaks the running version: dropped or renamed columns, new non-null columns without defaults (OPS-4).
- An Azure resource created outside Terraform, or one that leaves the free or lowest-cost tier without saying so (OPS-1).
- Behaviour that contradicts the requirements doc or the spec.

**Should fix**
- A BR rule or failure path without a unit test (TEST-1). If a unit test can't cover it, the spec should list a manual check. Missing integration tests are not a finding: they are out of scope for now (TEST-2).
- Errors not returned as Problem Details with a correlation id (ARC-2).
- Meal slot types hard-coded (ARC-5).
- Work from the backlog or a later delivery phase.
