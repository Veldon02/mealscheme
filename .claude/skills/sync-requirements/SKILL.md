---
name: sync-requirements
description: Bring docs/meal-scheme-business-requirements.md and the online requirements doc back in sync. Use whenever either one changes or the user asks about requirements drift.
---

The online doc is https://claude.ai/artifact/QduSCnRtsdmmPwJkvdqyRb and the repo copy is `docs/meal-scheme-business-requirements.md`. The online doc is the source of truth unless the user says the repo copy has newer edits.

1. Read the online doc with the Claude Docs tools (not a web fetch) and export or read it as markdown.
2. Diff it against the repo copy, ignoring whitespace-only differences.
3. If they match, say so and stop.
4. Otherwise show the user the differences section by section and which side you will update. If edits exist on both sides, ask before merging them.
5. Apply the update. For the repo copy, keep the file's markdown style. For the online doc, edit only the changed sections.
6. Offer a commit of the repo copy with a message naming the changed ids (e.g. `Sync requirements doc: TEST-4 end-to-end out of scope`). Ask before committing, and never add a Co-Authored-By line.
