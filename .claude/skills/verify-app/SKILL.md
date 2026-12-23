---
name: verify-app
description: Prove a meal-scheme change works by running the checks and the local system, and report evidence. Use after building a feature, before /open-pr, or when asked whether something works.
---

Verify the current change and report evidence, not a summary.

1. Run `bash scripts/check.sh` and keep the last lines of output. If it fails, fix the cause and rerun; don't weaken or skip a test to get green.
2. If the change touches the API, database or frontend and the system is scaffolded: make sure `.env` exists (if not, tell the user to copy `.env.example`; don't read `.env`), run `docker compose up --build -d`, then:
   - hit the health check endpoint (OPS-6) and the endpoints this change adds or changes, including one failure case that should return Problem Details;
   - run the manual checks listed in the change's spec in `docs/specs/`, since integration tests are out of scope for now (TEST-2);
   - read `docker compose logs api --tail 50` for errors, and confirm nothing logs tokens or personal data (SEC-10).
3. List the manual checks the user should still do on desktop and phone (TEST-4 leaves browser flows to people).
4. Report: commands run, pass/fail with the key output lines, requests made and their status codes, and anything not verified and why.

Leave the compose stack running unless the user asks to stop it.
