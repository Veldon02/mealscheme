#!/usr/bin/env bash
# Every pre-PR check in one place. CI runs this too, so local and CI agree.
#   bash scripts/check.sh            all areas
#   bash scripts/check.sh --changed  only areas with uncommitted changes
# Areas that are not scaffolded yet are skipped.
set -euo pipefail

cd "$(dirname "$0")/.."

only_changed=false
[ "${1:-}" = "--changed" ] && only_changed=true

should_check() {
  local area="$1"
  if $only_changed; then
    [ -n "$(git status --porcelain -- "$area" 2>/dev/null)" ]
  else
    return 0
  fi
}

ran=0

if should_check backend && [ -f backend/MealScheme.slnx ]; then
  echo "== backend: format, build, test"
  dotnet format backend --verify-no-changes
  # The line above skips generated files, and EF Core writes some with a BOM and CRLF.
  dotnet format whitespace backend --folder --include-generated --exclude '**/obj/**' '**/bin/**' --verify-no-changes
  dotnet build backend --nologo -warnaserror
  dotnet test backend --nologo --no-build
  ran=1
fi

if should_check frontend && [ -f frontend/package.json ]; then
  echo "== frontend: lint, test, build"
  (cd frontend && npm run --if-present lint && npm test --if-present && npm run --if-present build)
  ran=1
fi

if should_check infra && ls infra/*.tf >/dev/null 2>&1; then
  if command -v terraform >/dev/null 2>&1; then
    echo "== infra: fmt, validate"
    terraform -chdir=infra fmt -check -recursive
    terraform -chdir=infra init -backend=false -input=false >/dev/null
    terraform -chdir=infra validate
    ran=1
  else
    echo "== infra: skipped, terraform is not installed" >&2
  fi
fi

[ "$ran" -eq 0 ] && echo "Nothing to check yet."
echo "All checks passed."
