---
name: plan-review
description: Engineering review of a spec or implementation plan for meal-scheme before code is written. Use after /spec or when the user asks to check a plan.
argument-hint: "[path to spec, defaults to the newest in docs/specs]"
---

Review the plan in: $ARGUMENTS (if empty, the newest file in `docs/specs/`). Report only problems that would cause a bug, rework or a missed requirement; skip style.

Check:
- **Coverage**: every requirement id in scope has behaviour and at least one unit test or manual check. Every BR rule touched has a unit test (TEST-1); auth, household isolation and each endpoint's failure paths have unit tests where possible and manual checks for the rest (SEC-2). Integration tests are out of scope for now (TEST-2), so don't ask for them.
- **Layers** (ARC-1): rules sit in Domain or Application, not endpoints or the UI.
- **Extension points**: household scoping on every new table (ARC-4), slot types from data (ARC-5), library items open to later fields (ARC-6).
- **Data**: migrations are backward compatible with the running version (OPS-4); unique indexes match the normalization rules.
- **Errors**: Problem Details with correlation id and per-field validation errors (ARC-2).
- **Security**: SEC-1 to SEC-10 where relevant, especially no tokens or personal data in logs.
- **Cost and scope**: nothing that leaves the free or lowest-cost tier, nothing from the backlog or a later phase.
- **Open questions**: anything ambiguous that should go back to the user rather than be guessed.

Give a verdict (ready / ready after fixes / needs rework) and a numbered list of findings, each with the section it affects and a concrete fix. Edit the spec only if the user agrees.
