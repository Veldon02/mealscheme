# meal-scheme

Shared weekly meal planner for one household. ASP.NET Core API, a TypeScript SPA, PostgreSQL on Neon, Azure via Terraform.

## Requirements are the source of truth

- `docs/meal-scheme-business-requirements.md` holds every requirement, with ids such as BR-3, ARC-1, SEC-2. Read the relevant section before building a feature, and cite the ids in specs, tests, commit messages and PR descriptions, so each change traces back to a requirement.
- The repo copy mirrors the online doc at https://claude.ai/artifact/QduSCnRtsdmmPwJkvdqyRb. A change to one must be made to the other in the same piece of work (`/sync-requirements`).
- If a requirement is ambiguous, ask instead of guessing, then record the answer in the doc. The doc's backlog items are out of scope until moved into the MVP.
- Work follows the five delivery phases in the doc. Don't build ahead of the current phase.

## Commands

All checks: `bash scripts/check.sh` (what CI runs; skips parts that aren't scaffolded yet). `bash scripts/check.sh --changed` checks only areas with uncommitted changes.

- Backend: `dotnet build backend`, `dotnet test backend`, one project: `dotnet test backend/tests/<Project>`, one test: add `--filter "FullyQualifiedName~<Name>"`. Format: `dotnet format backend`.
- Frontend, from `frontend/` on Node 26: `npm ci`, `npm run dev`, `npm run lint`, `npm run format`, `npm test`, one file: `npm test -- <name>`, and `VITE_API_ORIGIN=http://localhost:8080 npm run build`.
- After an API change: `dotnet build backend` refreshes `backend/openapi/MealScheme.Api.json`, then `npm run generate` in `frontend/` updates the client. Commit both (ARC-3).
- Local system: copy `.env.example` to `.env`, then `docker compose up --build`.
- Infra: `terraform -chdir=infra fmt -recursive` and `terraform -chdir=infra validate`. Never `plan` or `apply` against production from here: deploys go through the pipeline (OPS-3).

## Decisions not visible in the code

- Backend layers (ARC-1): Domain depends on nothing, Application on Domain, Infrastructure on Application, Api wires them up. Business rules live in Domain or Application so they are testable without HTTP or a database.
- Every table carries a household id and every query filters by it (ARC-4, SEC-2). A missing filter leaks one household's meals to another, and no automated test catches it while integration tests are out of scope (TEST-2), so check it by hand and in review.
- Meal slot types come from data, not enums or switch statements (ARC-5).
- The frontend is React with Vite, Base UI and CSS Modules (`docs/adr/0003-frontend-stack.md`). Its folder, import and test rules are in `.claude/rules/frontend.md`.
- End-to-end and browser tests are out of scope (TEST-4), and so are integration tests for now (TEST-2). Write unit tests instead, and list what they can't cover as manual checks in the spec.
- Free or lowest-cost Azure tiers are a hard constraint. Flag anything that costs money.
- The dev machine is Windows; the shell scripts run under Git Bash and in CI on Linux, so keep them POSIX.

## Git

- Never add a Co-Authored-By line or any Claude attribution to commit messages (a hook enforces it).
- Ask before committing or pushing. Branch off `main` for each piece of work.

## Workflow

`/spec` → `/plan-review` → build in a fresh session → `/verify-app` → `/open-pr`. New architecture decisions: `/adr`. Review rules live in `REVIEW.md`.
