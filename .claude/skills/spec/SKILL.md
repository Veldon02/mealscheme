---
name: spec
description: Turn a feature or phase into a written spec tied to requirement ids, by interviewing the user. Use before building anything non-trivial in meal-scheme.
argument-hint: "<feature or phase, e.g. 'phase 3 library' or 'rename library item'>"
---

Write a spec for: $ARGUMENTS

1. Read the matching sections of `docs/meal-scheme-business-requirements.md` and list the requirement ids in scope. Check which delivery phase this belongs to; if it is ahead of the current phase or on the backlog, say so and stop.
2. Read the existing code and ADRs that this touches.
3. Interview the user about whatever the requirements leave open: edge cases, error behaviour, UX details, data shape. Ask a few questions at a time, and skip anything the doc already answers. Answers that change a requirement go into the requirements doc too (then `/sync-requirements`).
4. Write `docs/specs/<NN>-<slug>.md` with these sections:
   - **Requirements**: the ids, one line each.
   - **Behaviour**: what the user and the API see, including failure cases and their Problem Details.
   - **Design**: domain model changes, endpoints, migrations (backward compatible, OPS-4), and which layer each rule lives in.
   - **Acceptance tests**: the unit tests that define done, plus the manual `/verify-app` checks for what unit tests can't cover. No integration tests for now (TEST-2) and no end-to-end tests (TEST-4). Backend tests are named `{what is tested}_{case}_{expected result}` and mapped to ids with `[Trait("Requirement", "BR-4")]`. Frontend tests follow `.claude/rules/frontend.md`, and the spec's list maps them to ids.
   - **Out of scope**.
5. Keep it short enough to review in a few minutes. Then suggest `/plan-review`, and building it in a fresh session that starts from the spec.
