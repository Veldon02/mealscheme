# 0003 Frontend stack

## Status

Accepted, 2026-12-25.

## Context

The frontend is a single-page app in TypeScript. The requirements left the choice open between Angular and React. These requirements constrain it:

- **ENTRY-2, ENTRY-3, UX-4**: the entry picker is a searchable dropdown that can create a new item in place, and it must work by keyboard and by touch.
- **UX-1, UX-2**: one week view with two custom layouts, a 7-column grid on desktop and a vertical list on a phone.
- **SEC-7**: a Content-Security-Policy, on static hosting that can't generate a nonce per request.
- **PERF-1**: a week renders in under 2 seconds on a mid-range phone over 4G.
- **ARC-3, ARC-7, TEST-3**: an API client that may be generated from OpenAPI, linting and formatting in CI, and unit tests for components with logic.
- **Cost**: free or lowest-cost tiers are a hard constraint.

## Decision

The frontend is a React 19 app built with Vite and written in TypeScript. Base UI (`@base-ui/react`) provides unstyled, accessible components, styled with CSS Modules. React Router handles routing and TanStack Query handles server data. Orval generates the API client from the backend's OpenAPI file. Vitest and Testing Library run the unit tests, and ESLint and Prettier enforce linting and formatting. TypeScript stays on 6.0 until the linting tools support 7.

## Consequences

Easier:

- Base UI documents a combobox that creates new items, which is the pattern ENTRY-3 needs.
- Components come without a look of their own, so the two week layouts don't have to override one.
- Styles ship as plain CSS files, which allows a policy without `unsafe-inline` for styles. Checked in a browser with the hello page. Later components need the same check.
- No cost: every package is open source, and the build is static files that fit a free hosting plan.

Harder:

- All styling is ours to write.
- The stack is several separate packages, so there are more updates and more dependency scan results to handle (SEC-9) than with one framework that includes everything.
- React sets few conventions, so the folder structure and state rules have to be written down and kept in review.

Follow-up work:

- Frontend spec for phase 1: scaffold `frontend/`, build the hello page, add the frontend to Docker Compose (OPS-2), and check the Content-Security-Policy in a browser.
- Decide the frontend hosting and the auth flow. Both are separate decisions.
- Move to TypeScript 7 once `typescript-eslint` supports it.

## Alternatives considered

- **Angular with Angular Material**: one vendor and one upgrade path, with routing, forms and HTTP included. Creating an item from the dropdown would be ours to build, and Angular adds component styles at runtime, which makes a strict style policy hard on static hosting.
- **React with MUI**: faster to a finished look, but its design has to be overridden for the week layouts, and it also adds styles at runtime.
