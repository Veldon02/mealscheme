---
name: open-pr
description: Check, review, commit and open a pull request for the current meal-scheme change, with the evidence in the PR body.
disable-model-invocation: true
---

Ship the current change as a pull request. Stop and report at the first step that fails.

1. If on `main`, create a branch named after the change (e.g. `feat/library-rename`).
2. Run `bash scripts/check.sh`. It must pass.
3. Run the `reviewer` subagent on the diff against `main`. Fix findings it marks as blocking, rerun the checks, and list the rest for the user.
4. Check the definition of done from the requirements doc: requirement ids linked, tests written and passing, rules enforced in the API, Problem Details for errors, no secrets, infra in Terraform.
5. Draft a commit message: a short imperative subject, a body naming the requirement ids. No Co-Authored-By line or other Claude attribution. Show it and ask before committing.
6. Ask before pushing. Then push with `git push -u origin <branch>` and open the PR with `gh pr create`. The PR body has: summary, requirement ids, tests added, the check.sh result with the commit SHA, review findings left open, and manual checks still needed on desktop and phone.
7. Never merge the PR; that is the user's call.
