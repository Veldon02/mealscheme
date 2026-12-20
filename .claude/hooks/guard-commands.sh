#!/usr/bin/env bash
# PreToolUse guard for Bash and PowerShell calls.
# Exit 2 blocks the call and shows stderr to Claude. Deny rules in settings.json
# only match Bash command text, so this also covers the PowerShell tool.
set -u

input="$(cat)"

block() {
  echo "Blocked by .claude/hooks/guard-commands.sh: $1" >&2
  exit 2
}

# Commit messages must not carry Claude attribution (project rule).
if printf '%s' "$input" | grep -qiE 'git[^"]*commit' &&
   printf '%s' "$input" | grep -qiE 'co-authored-by:[^"]*(claude|anthropic)'; then
  block "commit messages in this repo must not contain a Co-Authored-By Claude line. Remove it and commit again."
fi

# Production and history-destroying commands run only by the human or the pipeline.
if printf '%s' "$input" | grep -qE 'terraform[^"]*[[:space:]](apply|destroy)([[:space:]"]|$)'; then
  block "terraform apply/destroy runs only in the deploy pipeline (OPS-3)."
fi
if printf '%s' "$input" | grep -qE 'git[^"]*push[^"]*(--force|[[:space:]]-f([[:space:]"]|$))'; then
  block "force push is not allowed."
fi
if printf '%s' "$input" | grep -qE 'git[^"]*reset[^"]*--hard|git[^"]*[[:space:]]clean[[:space:]]|gh[[:space:]]+pr[[:space:]]+merge'; then
  block "this command discards work or merges a PR; ask the user to run it."
fi

exit 0
