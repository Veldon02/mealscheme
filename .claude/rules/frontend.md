---
paths:
  - "frontend/**"
---

# Frontend rules

React sets few conventions, so these are ours (ADR 0003). The structure follows the Vite app of bulletproof-react.

## Structure

- Imports go one way: shared folders (`components`, `config`, `lib`, `api`, ...) → `features` → `app`. A feature never imports another feature. If a page needs two, its route in `app/routes` combines them. ESLint enforces this.
- `testing/` may import from `app`. Only tests import `testing/`.
- A feature holds only the subfolders it needs: `components`, `hooks`, `utils`. Create `src/hooks`, `src/utils` and the like with their first file.
- No `index.ts` files that only re-export. Import the file itself, through the `@/` alias for `src/`.
- File and folder names are kebab-case.
- `src/api/generated/` is written by `npm run generate`. Never edit it. After an API change, build the backend, generate, and commit both.
- `apiFetch` in `lib/api-client.ts` is the only place that calls `fetch`. It never logs URLs or bodies (SEC-10).

## Pages

- UI texts live only in `config/strings.ts` (UX-10). No test or lint rule checks this, so check it in review.
- Never show `title` or `detail` from Problem Details, or a stack trace. Show our own text and the error id (ARC-2).
- Use `<Loading />` and `<RequestError />` from `components/request-state/` for every request.
- The Content-Security-Policy allows no inline styles, inline scripts or `data:` URLs (SEC-7). The dev server sends no policy, so check new pages in the Compose build too. Whoever first uses Base UI's `ScrollArea`, `Select` or `PasswordField` adds the styles they would otherwise inline to our own CSS.
- Every `VITE_` variable ends up in public JavaScript, so none may hold a secret (SEC-5).

## Unit tests

Vitest, Testing Library and jsdom (TEST-3). No test starts a server or a browser (TEST-4).

- **Place**: beside the file it tests, `loading.tsx` and `loading.test.tsx`.
- **Names**: one `describe` per file, named after the component or function, then `it('shows the error id when the API sent one')`: a lowercase sentence in the present tense that says what happens and when, without "should". No requirement ids: the spec maps tests to them.
- **Structure**: arrange, act and assert, separated by blank lines, with one behaviour per test and no branching. No nested `describe`, unless a file tests several functions.
- **Queries**: find elements the way a user does, by role and text. A test id is the last resort. Never test state or props from the inside.
- **Setup**: each test calls a function that returns what it needs, instead of sharing variables through `beforeEach`. Hooks are only for starting, resetting and cleaning up. Render with `renderWithProviders` from `testing/render.tsx`.
- **Network**: MSW answers the requests, so tests run the real `apiFetch`, generated hooks and query settings. Each test states its responses with `server.use(...)`, and a request without a handler fails.
- **Test data**: from phase 3 on, factory functions with overrides in `testing/factories/`, e.g. `createDish({ name: 'Lasagna' })`. A test passes only the values it checks.
- **Time**: fake timers only in tests about time.
