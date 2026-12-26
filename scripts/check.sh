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

# Fails if a generated file or folder differs from the copy made before it was regenerated. Not compared with git,
# so uncommitted but current files pass. In CI the copy is the committed version.
snapshots="$(mktemp -d)"
trap 'rm -rf "$snapshots"' EXIT

fail_if_changed() {
  local snapshot="$1" current="$2"
  if ! diff -r "$snapshot" "$current"; then
    echo "$current was out of date and has been regenerated. Review the change and run the checks again." >&2
    exit 1
  fi
}

ran=0

if should_check backend && [ -f backend/MealScheme.slnx ]; then
  echo "== backend: format, build, test"
  dotnet format backend --verify-no-changes
  # The line above skips generated files, and EF Core writes some with a BOM and CRLF.
  dotnet format whitespace backend --folder --include-generated --exclude '**/obj/**' '**/bin/**' --verify-no-changes
  cp backend/openapi/MealScheme.Api.json "$snapshots/openapi.json"
  # Without this file the build always writes the document. With it, an up-to-date build skips that and would miss
  # an edited or restored copy.
  rm -f backend/src/MealScheme.Api/obj/MealScheme.Api.OpenApiFiles.cache
  dotnet build backend --nologo -warnaserror
  fail_if_changed "$snapshots/openapi.json" backend/openapi/MealScheme.Api.json
  dotnet test backend --nologo --no-build
  ran=1
fi

# The client is generated from backend/openapi, so a change there can leave it out of date (ARC-3).
if { should_check frontend || should_check backend/openapi; } && [ -f frontend/package.json ]; then
  echo "== frontend: audit, generated client, lint, test, build"
  [ -d frontend/node_modules ] || npm --prefix frontend ci
  npm --prefix frontend audit --audit-level=high
  cp -r frontend/src/api/generated "$snapshots/client"
  npm --prefix frontend run generate
  fail_if_changed "$snapshots/client" frontend/src/api/generated
  npm --prefix frontend run lint
  npm --prefix frontend test
  VITE_API_ORIGIN=http://localhost:8080 npm --prefix frontend run build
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
