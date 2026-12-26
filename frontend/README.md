# Frontend

Single-page app in TypeScript: React, Vite and Base UI ([ADR 0003](../docs/adr/0003-frontend-stack.md)). It needs Node 26.

- `src/app` - puts the app together: providers, router, one thin file per page
- `src/features` - one folder per feature
- `src/components`, `src/config`, `src/lib` - shared by the features
- `src/api/generated` - the API client, written by `npm run generate`. Never edit it
- `src/testing` - test setup and helpers. Unit tests sit beside the file they test (TEST-3)
- `Dockerfile`, `nginx/` - image for the local system only (OPS-2)

The folder, import and test rules are in [.claude/rules/frontend.md](../.claude/rules/frontend.md).

## Commands

Run from `frontend/`, after `npm ci`:

| Command            | Purpose                                                                        |
| ------------------ | ------------------------------------------------------------------------------ |
| `npm run dev`      | Dev server at http://localhost:5173. It needs the API at http://localhost:8080 |
| `npm run build`    | Type check, then build into `dist/`                                            |
| `npm run lint`     | ESLint and the Prettier check                                                  |
| `npm run format`   | Formats with Prettier                                                          |
| `npm test`         | Unit tests, one run                                                            |
| `npm run generate` | Writes the API client from `backend/openapi/MealScheme.Api.json` (ARC-3)       |

After an API change, run `dotnet build backend`, which refreshes that JSON file, then `npm run generate`, and commit both. `scripts/check.sh` fails if either is out of date.

## Configuration

`VITE_API_ORIGIN` is the API's address, e.g. `http://localhost:8080`, and the only setting. It is fixed at build time, and a build fails without it. `npm run dev` reads it from `.env.development`. Compose passes it as a build argument. It is public, like every `VITE_` variable (SEC-5).

The browser calls the API directly, so the API has to allow the frontend's origin: `Cors__AllowedOrigins__0`, `__1`, ... (SEC-4).
