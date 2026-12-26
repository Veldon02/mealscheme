# 02 Frontend hello page

Delivery phase 1 (walking skeleton), frontend part. It ends with a React app in `frontend/` that shows the answer of `GET /api/hello`, its unit tests, and the whole system running under Docker Compose. The stack is decided in [ADR 0003](../adr/0003-frontend-stack.md). Hosting and pipelines get their own specs.

## Requirements

- **ARC-2**: the page turns Problem Details into a readable error and shows the correlation id.
- **ARC-3**: the API client is generated from the OpenAPI document.
- **ARC-7**: ESLint, Prettier and type checking run in `scripts/check.sh`.
- **OPS-2**: Docker Compose runs the API, the frontend and PostgreSQL.
- **SEC-1**: the page uses the anonymous `GET /api/hello`, and both are deleted in phase 2.
- **SEC-4**: the API allows only the frontend's origins. HTTPS and HSTS for the frontend belong to the hosting spec.
- **SEC-5**: the build takes no secrets. Every `VITE_` variable ends up in public JavaScript.
- **SEC-7**: a strict Content-Security-Policy and the other security headers, checked in a browser.
- **SEC-9**: `npm audit` at level high, so a known high or critical vulnerability fails the checks.
- **TEST-3**: unit tests for the parts with logic.
- **UX-10**: all UI texts in one file. No test checks this, so it is a review rule.

## Behaviour

| Situation | What the user sees at `/` |
| --- | --- |
| Request running | "Loading…" |
| Still running after 3 seconds | "Waking up the server…" replaces it. The API scales to zero, so the first request after idle time is slow (AVL-1). |
| `200` | The message as the page heading, and "API version: `<version>`" below it. |
| Error response with status 500 or higher | "Something went wrong on the server.", the line "Error id: `<correlationId>`", and a **Try again** button. The line is left out when the response has no correlation id, e.g. an HTML error page from the hosting platform. |
| No response: API down, browser offline, request blocked by CORS, or no answer within 60 seconds | "Can't reach the server. Check your connection and try again." and **Try again**. |
| Any other failure, e.g. a 404 | "Something went wrong.", the error id if there is one, and **Try again**. |

- **Try again** sends the request again and starts over from "Loading…", with a new 3-second count.
- There are no automatic retries, so an error shows as soon as it happens. Nothing refetches when the window regains focus.
- The page never shows `title` or `detail` from Problem Details. The texts come from our own strings.
- Any other path shows "Page not found" with a link to `/`. A crash while rendering shows "Something went wrong." with the same link, never a stack trace.

The API itself doesn't change.

## Design

**Reaching the API (SEC-4).** The browser calls the API's own origin directly, and CORS allows it. Azure Static Web Apps Free can't put a Container App under `/api`, so production is expected to work this way too, and using it locally finds CORS and CSP mistakes early. Local origins:

| | Address |
| --- | --- |
| API | `http://localhost:8080` |
| Frontend in Compose | `http://localhost:3000` |
| Vite dev server | `http://localhost:5173`, with `strictPort`, because another port would fail CORS |

Compose and `launchSettings.json` pass both frontend origins to the API as `Cors__AllowedOrigins__0` and `__1`. `appsettings.json` keeps its empty list.

**Configuration.** `VITE_API_ORIGIN` is the only setting, fixed at build time. `frontend/.env.development` (committed, not a secret) sets it to `http://localhost:8080`. A build fails if it is missing. That file applies only to `npm run dev`, so the other places set the value themselves: `scripts/check.sh` for its build, the Compose build argument, and the Vitest config, which uses a made-up address.

**Structure.** It follows the Vite app of [bulletproof-react](https://github.com/alan2207/bulletproof-react/blob/master/docs/project-structure.md), a widely used reference for structuring React apps. Committing the generated client next to the app code follows the [FastAPI full-stack template](https://github.com/fastapi/full-stack-fastapi-template/tree/master/frontend). Only the structure is taken, not the code.

```
frontend/
  orval.config.ts  vite.config.ts  eslint.config.js  Dockerfile  nginx/
  src/
    main.tsx                 mounts the app
    app/                     puts the app together
      index.tsx              App: provider and router
      provider.tsx           global providers (TanStack Query, Base UI)
      router.tsx             route list
      routes/                one thin file per page: home.tsx, not-found.tsx
    features/
      hello/components/      hello.tsx, its CSS module, its test
    components/              shared by several features
      request-state/         loading.tsx, request-error.tsx
      ui/button/             Base UI button with our styles
      errors/main-error.tsx  shown when a page crashes
    config/                  env.ts, paths.ts, strings.ts (UX-10)
    lib/                     libraries set up for this app
      api-client.ts          apiFetch, the one place that calls fetch
      api-error.ts
      react-query.ts         query defaults
    api/generated/           written by Orval, never edited
    styles/global.css        design tokens as CSS variables, base styles
    testing/                 setup.ts, server.ts (MSW), render.tsx
```

Rules taken from the reference:
- **Imports go one way**: shared folders → `features` → `app`. A feature never imports another feature. If a page needs two, its route in `app/routes` combines them. ESLint enforces this with `import-x/no-restricted-paths`, and `eslint.config.js` builds the list from the folders in `features/`, so a new feature is covered without a config change. The rule needs `eslint-import-resolver-typescript`, set through `import-x/resolver-next`. Without it, ESLint can't find TypeScript files or the `@/` alias, and the rule reports nothing. `testing/` may import from `app`, because its render helper uses the real provider, and only tests import `testing/`. (`eslint-plugin-import`, which the reference uses, doesn't support ESLint 10.)
- A feature holds only the subfolders it needs: `components`, `hooks`, `utils`. `src/hooks`, `src/utils` and the like appear with their first file.
- No `index.ts` files that only re-export. Import the file itself, through the `@/` alias for `src/`.
- File and folder names are kebab-case.

Where this app differs: features have no `api/` folder, because Orval generates those request functions and hooks, and a test sits beside the file it tests instead of in `__tests__` (see Acceptance tests). Not adopted: axios, Tailwind, Zustand, Storybook, Playwright, a code generator and commit hooks. ADR 0003 chose other tools, or nothing here needs them.

These rules, the test conventions below and "UI texts only in `config/strings.ts`" (UX-10) go into a new `.claude/rules/frontend.md`, since React sets none (ADR 0003).

**API client (ARC-3).** Two generated things are committed, so API changes show up in the PR diff and the frontend builds without .NET:
- `backend/openapi/MealScheme.Api.json`: `OpenApiDocumentsDirectory` in `MealScheme.Api.csproj` moves here from the build output, so every API build refreshes it.
- `frontend/src/api/generated/`: `npm run generate` runs Orval on that file, with `client: 'react-query'`, `httpClient: 'fetch'`, `mode: 'tags-split'`, `clean: true`, `indexFiles: false` (no re-exporting `index.ts`), `includeHttpResponseReturnType: false`, and `apiFetch` as the mutator. ESLint and Prettier ignore the folder, and `.gitattributes` marks both paths as `linguist-generated`.

**`apiFetch(url, init)`** in `lib/api-client.ts` adds `VITE_API_ORIGIN` to the path, because Orval's own fetch call neither knows it nor throws on error statuses. It combines the caller's abort signal with a 60-second timeout. For a status outside 200–299 it throws `ApiError` with `status` and an optional `correlationId`, read from the body if that is JSON. A failed or timed-out fetch throws `ApiError` with no status. An aborted request stays an `AbortError`. It never logs URLs or bodies.

**TanStack Query** defaults: `retry: false`, `refetchOnWindowFocus: false`, and `networkMode: 'always'`. The default network mode pauses requests while offline, which would show "Loading…" forever instead of an error. Phase 4 can choose its own refetch settings (BR-13).

**Loading and request errors** live in `components/request-state/`, because every later page needs them and the hello feature is deleted in phase 2:
- `<Loading />` shows "Loading…" and, after 3 seconds, the "Waking up the server…" hint.
- `<RequestError error onRetry />` picks the text for the error, shows the error id if there is one, and has the Try again button.

`hello.tsx` only calls the generated hook and chooses between these two and the message.

**Router.** React Router with `createBrowserRouter`: `/`, a `*` route for unknown paths, and one root `ErrorBoundary` that shows `main-error.tsx` for rendering errors. Paths come from `config/paths.ts`. `router.tsx` also exports the route list. A test passes it to `createMemoryRouter`, because the app's router is created once and keeps its page from one test to the next.

**Base UI.** Try again is the Base UI `Button`. The app is wrapped in `<CSPProvider disableStyleElements>`, because `ScrollArea`, `Select` and `PasswordField` otherwise add inline `<style>` tags that the policy blocks. Whoever first uses one of them adds the missing rules to our own CSS.

**Security headers (SEC-7).** On every response, errors included:

```
Content-Security-Policy: default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src <API origin>; base-uri 'none'; form-action 'none'; frame-ancestors 'none'
X-Content-Type-Options: nosniff
Referrer-Policy: no-referrer
X-Frame-Options: DENY
```

`build.assetsInlineLimit` is 0, because Vite turns small images into `data:` URLs, which this policy blocks. The Vite dev server sends no policy, since it needs inline scripts.

**Docker (OPS-2).** `frontend/Dockerfile` builds with `node:26` (`npm ci`, `npm run build`) and serves `dist/` from `nginxinc/nginx-unprivileged` on port 8080. The image is for the local system only: production uses static hosting, and the hosting spec carries these headers over. One build argument, `VITE_API_ORIGIN`, feeds both the bundle and `connect-src`, so they can't differ.
- `frontend/.dockerignore` leaves out `node_modules`, `dist` and `.env*.local`. Packages installed on Windows would otherwise replace the Linux ones in the image.
- Unknown paths return `index.html`, so the router handles them. A missing file under `/assets/` returns 404.
- The headers are set once, at server level. An `add_header` inside a `location` would drop all of them for that path.
- The `frontend` service publishes `3000:8080` and doesn't depend on `api`, so the page can be seen with the API down.

**Tooling.** Exact versions are pinned in `package-lock.json`, on Node 26 (`engines: ^26.0.0`), which jsdom and Vitest support from 26.0. TypeScript stays on 6.0: `typescript-eslint` doesn't support 7 yet. Scripts: `dev`, `build` (type check, then Vite), `lint` (ESLint, then `prettier --check`), `format`, `test` (one run, no watch) and `generate`.

**`scripts/check.sh`**
- Backend: fails if the build changes `backend/openapi/MealScheme.Api.json`. It compares the file before and after the build, not against git, so an uncommitted but current file passes. It deletes the build's cache file for that step first, because an up-to-date build otherwise skips writing the document and misses a stale copy. In CI the checkout is the committed version, so a forgotten commit fails there.
- Frontend: runs `npm ci` if `node_modules` is missing, then `npm audit --audit-level=high`, lint, test and build, with `VITE_API_ORIGIN=http://localhost:8080` for the build. It also runs `generate` and fails if that changes `src/api/generated/`, compared the same way.
- With `--changed`, a change in `backend/openapi` triggers the frontend checks too, because the client may be out of date.

**Docs in the same change**: `README.md`, `frontend/README.md`, `CLAUDE.md` (the frontend is scaffolded, and its commands), the "frontend joins once it is scaffolded" comment in `docker-compose.yml`, and `.claude/skills/spec/SKILL.md`, whose test naming rule then applies to the backend only.

**Layers, migrations, cost.** No domain, database or endpoint changes. Nothing here costs money.

## Acceptance tests

Unit tests with Vitest, Testing Library and jsdom. No test starts a server or a browser.

**Conventions.** They follow the Testing Library, TanStack Query and Vitest docs and common practice in large React projects (Base UI, Grafana, Actual Budget), not the backend's naming:
- **Place**: beside the file it tests, `loading.tsx` and `loading.test.tsx`.
- **Names**: one `describe` per file, named after the component or function, then `it('shows the error id when the API sent one')`. A name is a lowercase sentence in the present tense that says what happens and when, without "should". Requirement ids are not in the code: the list below maps tests to them.
- **Structure**: arrange, act and assert, separated by blank lines, with one behaviour per test and no branching. No nested `describe`, unless a file tests several functions.
- **Queries**: find elements the way a user does, by role and text. A test id is the last resort. Never test state or props from the inside.
- **Setup**: each test calls a function that returns what it needs, instead of sharing variables through `beforeEach`. Hooks are only for starting, resetting and cleaning up.
- **Network**: MSW answers the requests, so tests run the real `apiFetch`, generated hooks and query settings. `testing/setup.ts` starts it with `onUnhandledFrame: 'error'`, so a request without a handler fails, and resets the handlers after each test. Each test states its own responses with `server.use(...)`.
- **Test data**: from phase 3 on, factory functions with overrides, e.g. `createDish({ name: 'Lasagna' })`, in `testing/factories/`. A test passes only the values it checks. The hello page needs none.
- **Time**: fake timers only in tests about time.

`testing/render.tsx` has the one shared helper, `renderWithProviders(ui)`. It creates the `user-event` user, renders inside the app's real provider with a new query client, so no cached data passes between tests, and returns both.

ESLint checks these where it can: `@vitest/eslint-plugin` (recommended rules, plus `it` everywhere, lowercase names and no "should") and `eslint-plugin-testing-library` (`flat/react`).

**`lib/api-client.test.ts`**, `apiFetch` (ARC-2)
- returns the body of a successful response
- throws the status and correlation id of a Problem Details response
- throws without a correlation id when the error body is not JSON
- throws without a status when the network fails
- throws without a status after 60 seconds without an answer
- throws an AbortError when the caller aborts

**`lib/react-query.test.tsx`**, `query defaults` (TEST-3)
- fails instead of waiting when the browser is offline

**`components/request-state/loading.test.tsx`**, `Loading` (TEST-3)
- shows the loading text at first
- shows the waking up hint after 3 seconds

**`components/request-state/request-error.test.tsx`**, `RequestError` (ARC-2, TEST-3)
- shows the server error for status 500 and the general error for status 404
- shows the error id when the API sent one
- shows no error id when the API sent none
- shows the connection error when there was no response
- calls onRetry when Try again is clicked

**`features/hello/components/hello.test.tsx`**, `Hello` (TEST-3)
- shows the message and version
- shows the message after a failed request and Try again

**`app/router.test.tsx`**, `router` (TEST-3)
- shows the not found page with a link home for an unknown path
- shows an error without details when a page crashes (the test adds a page that throws under the root route)

**Checked by hand through `/verify-app`**, because unit tests can't cover them:
- `bash scripts/check.sh` passes. It fails after a hand edit in `src/api/generated/`, after an API change without a new client, and after an import from `features/` into `lib/` (ARC-3, ARC-7, SEC-9).
- After `docker compose up --build`, `http://localhost:3000` shows the message and version, with no CSP or other errors in the browser console (OPS-2, SEC-7).
- `curl -i` shows all four security headers on `/`, on an unknown path, on a file under `/assets/` and on a missing one, which returns 404 (SEC-7).
- `npm run dev` works against the Compose API and against `dotnet run`. A request with another `Origin` gets no `Access-Control-Allow-Origin` header (SEC-4).
- After `docker compose stop api`, the page shows the connection error. After `docker compose start api`, Try again shows the message.
- With the browser's network throttled until the request takes over 3 seconds, the hint appears.
- With `VITE_API_ORIGIN=http://localhost:8080/nope npm run dev` (Git Bash), the API answers 404 and the page shows the general error with an error id. The same id is in the API's log (ARC-2).
- By hand, for the user: the page fits a 375 px wide screen without scrolling sideways. A real phone is checked after the first deploy.

## Out of scope

- Frontend hosting, its domain, HTTPS and HSTS, `staticwebapp.config.json`, and the production `Cors__AllowedOrigins` value (hosting decision and infra spec). Browser caching of the built files goes there too.
- GitHub Actions workflows (CI/CD spec). They will call `scripts/check.sh`.
- Error tracking from the browser to Application Insights. The API's side is done, and OPS-5 doesn't say whether it includes the browser, so the infra spec has to settle it.
- Sign-in, the auth flow and cookies (phase 2). Cross-origin cookies will then need `credentials: 'include'` in `apiFetch` and `AllowCredentials` in the CORS policy.
- Accessibility (UX-9, out of scope for the whole app for now).
- The app's visual design, dark theme, layouts, icons and PWA support.
- End-to-end and browser tests (TEST-4).
