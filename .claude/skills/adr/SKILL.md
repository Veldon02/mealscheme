---
name: adr
description: Record an architecture decision for meal-scheme as a numbered ADR in docs/adr. Use when a choice is made that later readers couldn't infer from the code, such as the frontend framework or hosting option.
argument-hint: "<decision, e.g. 'frontend framework'>"
---

Write an ADR for: $ARGUMENTS

1. Find the next number from `docs/adr/` (four digits, starting at `0001`).
2. If the decision isn't made yet, lay out two or three options with their trade-offs against the requirements (cost constraint, ARC, TEST, OPS ids) and a recommendation, and ask the user to decide. Don't write the ADR until they do.
3. Write `docs/adr/<NNNN>-<slug>.md`:
   - **Status**: Accepted, with today's date.
   - **Context**: the problem and the requirement ids that constrain it.
   - **Decision**: one paragraph.
   - **Consequences**: what gets easier, what gets harder, what follow-up work it creates.
   - **Alternatives considered**: one line each with why not.
4. If the decision changes the requirements doc (e.g. picking Angular or React), update it and run `/sync-requirements`. If it changes a line in `CLAUDE.md` (e.g. "frontend framework is not chosen"), update that line too.
