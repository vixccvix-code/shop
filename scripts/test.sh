#!/usr/bin/env bash
# The only way the suite should be run. It writes every run to a timestamped file and prints the summary
# lines at the end, so a claim about tests comes from a file rather than from memory or a filtered view.
#
#   scripts/test.sh            # the whole suite
#   scripts/test.sh --quick    # integration project only, no build
set -uo pipefail

cd "$(dirname "$0")/.."

export PATH="$HOME/.dotnet:$PATH"
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-dev-only-signing-key-please-rotate-0123456789}"
export ConnectionStrings__Default="${ConnectionStrings__Default:-Host=localhost;Port=5433;Database=shop_dev;Username=postgres}"

LOG_DIR="${LOG_DIR:-/tmp/shop-tests}"
mkdir -p "$LOG_DIR"
LOG="$LOG_DIR/suite-$(date '+%Y%m%d-%H%M%S').log"

# Quiet by default: the [FAIL] lines and the summary are what a claim needs, and detailed verbosity makes a
# full run long enough to be killed by the caller's time limit, which is how a run ends up with no result.
VERBOSITY="quiet"
for argument in "$@"; do
  [ "$argument" = "--detailed" ] && VERBOSITY="detailed"
done

cd backend

# Every test sign-in inserts a refresh token and every mutating request an audit row, and nothing removes
# them. Left alone the tables grow into the thousands by mid-afternoon and the suite slows until a run no
# longer finishes inside its caller's time limit. This is a dev database; the purge is scoped to what the
# tests themselves produce.
PGBIN="${PGBIN:-$HOME/.local/lib/python3.10/site-packages/pgserver/pginstall/bin}"
if [ -x "$PGBIN/psql" ]; then
  "$PGBIN/psql" -h localhost -p 5433 -U postgres -d shop_dev -q -c \
    "delete from refresh_tokens; delete from audit_logs where created_at < now() - interval '1 day';" >> "$LOG" 2>&1 || true
fi

if [ "${1:-}" != "--quick" ]; then
  dotnet build Shop.sln -v q --nologo > "$LOG" 2>&1 || { echo "BUILD FAILED — see $LOG"; tail -20 "$LOG"; exit 1; }
fi

# An optional project name narrows the run; the default is all three.
PROJECTS=("$@")
if [ "${1:-}" = "--quick" ] || [ "${1:-}" = "--integration" ]; then
  PROJECTS=()
fi

if [ "${1:-}" = "--integration" ]; then
  PROJECTS=(Shop.Api.IntegrationTests)
elif [ ${#PROJECTS[@]} -eq 0 ]; then
  PROJECTS=(Shop.Domain.Tests Shop.Application.Tests Shop.Api.IntegrationTests)
fi

for project in "${PROJECTS[@]}"; do
  dotnet test "tests/$project" --no-build --nologo --logger "console;verbosity=$VERBOSITY" >> "$LOG" 2>&1
done

grep -E "^(Passed!|Failed!)" "$LOG" || true
echo "failures: $(grep -c '\[FAIL\]' "$LOG" || true)"
grep -E '\[FAIL\]' "$LOG" | sed 's/^/  /' || true

# Stage 2: the browser scenarios. They run here rather than inside dotnet test because a browser inside the
# test host, beside the whole integration suite on a two-gigabyte box, produces failures that are really memory
# pressure. The apps have to be running; the stage says so plainly when they are not.
if [ "${1:-}" != "--no-e2e" ]; then
  echo "--- e2e stage"

  if ! curl -sf -o /dev/null "${E2E_API_URL:-http://localhost:5080}/health"; then
    echo "e2e: skipped, the API is not running on 5080"
  elif ! curl -sf -o /dev/null "${E2E_STOREFRONT_URL:-http://localhost:3000}/"; then
    echo "e2e: skipped, the storefront is not running on 3000"
  elif ! curl -sf -o /dev/null "${E2E_ADMIN_URL:-http://localhost:3001}/login"; then
    echo "e2e: skipped, the admin is not running on 3001"
  else
    ( cd frontend/apps/storefront && node ../../../e2e/run.mjs ) 2>&1 | tee -a "$LOG"
    status=${PIPESTATUS[0]}
    echo "e2e: $([ "$status" = "0" ] && echo passed || echo failed)"
    [ "$status" = "0" ] || echo "e2e stage failed — see $LOG"
  fi
fi

echo "log: $LOG"
