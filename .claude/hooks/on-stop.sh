#!/usr/bin/env bash
# Stop hook: when Claude finishes a turn with uncommitted changes in backend/,
# frontend/ or infra/, run the checks for those areas. On failure, exit 2 so the
# output goes back to Claude to fix. Gives up after 3 blocked stops in a row so a
# check Claude can't fix doesn't loop.
set -u

cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
state=".claude/.stop-hook-count"

input="$(cat)"
if ! printf '%s' "$input" | grep -qE '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
  rm -f "$state"
fi

# Nothing to check if no code area changed.
if [ -z "$(git status --porcelain -- backend frontend infra 2>/dev/null)" ]; then
  rm -f "$state"
  exit 0
fi

count=$(cat "$state" 2>/dev/null || echo 0)
if [ "$count" -ge 3 ]; then
  rm -f "$state"
  echo "on-stop: checks still failing after 3 attempts; stopping. Tell the user what fails." >&2
  exit 0
fi

if output=$(bash scripts/check.sh --changed 2>&1); then
  rm -f "$state"
  exit 0
fi

echo $((count + 1)) > "$state"
printf 'scripts/check.sh --changed failed. Fix the cause, then finish.\n\n%s\n' "$(printf '%s' "$output" | tail -n 60)" >&2
exit 2
