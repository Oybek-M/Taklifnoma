#!/usr/bin/env bash
set -uo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

STEPS=()
STATUSES=()
DURATIONS=()
TOTAL_FAILED=0
TOTAL_SKIPPED=0

record_result() {
  local name="$1"
  local status="$2"
  local duration="$3"

  STEPS+=("$name")
  STATUSES+=("$status")
  DURATIONS+=("${duration}s")

  if [ "$status" = "FAIL" ]; then
    TOTAL_FAILED=$((TOTAL_FAILED + 1))
  elif [ "$status" = "SKIP" ]; then
    TOTAL_SKIPPED=$((TOTAL_SKIPPED + 1))
  fi
}

echo "=== Taklifnoma Local Verification Gate ==="
echo "Working directory: $REPO_ROOT"

# Step 1: install
echo ""
echo ">>> [1/14] install: pnpm install --frozen-lockfile"
start_time=$SECONDS
if pnpm install --frozen-lockfile; then
  record_result "install" "PASS" $((SECONDS - start_time))
else
  record_result "install" "FAIL" $((SECONDS - start_time))
fi

# Step 2: lint
echo ""
echo ">>> [2/14] lint: pnpm lint"
start_time=$SECONDS
if pnpm lint; then
  record_result "lint" "PASS" $((SECONDS - start_time))
else
  record_result "lint" "FAIL" $((SECONDS - start_time))
fi

# Step 3: typecheck
echo ""
echo ">>> [3/14] typecheck: pnpm typecheck"
start_time=$SECONDS
if pnpm typecheck; then
  record_result "typecheck" "PASS" $((SECONDS - start_time))
else
  record_result "typecheck" "FAIL" $((SECONDS - start_time))
fi

# Step 4: test (web)
echo ""
echo ">>> [4/14] test (web): pnpm test"
start_time=$SECONDS
if pnpm test; then
  record_result "test (web)" "PASS" $((SECONDS - start_time))
else
  record_result "test (web)" "FAIL" $((SECONDS - start_time))
fi

# Step 5: build (web)
echo ""
echo ">>> [5/14] build (web): pnpm build"
start_time=$SECONDS
if pnpm build; then
  record_result "build (web)" "PASS" $((SECONDS - start_time))
else
  record_result "build (web)" "FAIL" $((SECONDS - start_time))
fi

# Step 6: licenses (npm)
echo ""
echo ">>> [6/14] licenses (npm): node scripts/check-licenses.mjs"
start_time=$SECONDS
if node scripts/check-licenses.mjs; then
  record_result "licenses (npm)" "PASS" $((SECONDS - start_time))
else
  record_result "licenses (npm)" "FAIL" $((SECONDS - start_time))
fi

# Step 7: restore (api)
echo ""
echo ">>> [7/14] restore (api): dotnet restore apps/api/Taklifnoma.slnx"
start_time=$SECONDS
if dotnet restore apps/api/Taklifnoma.slnx; then
  record_result "restore (api)" "PASS" $((SECONDS - start_time))
else
  record_result "restore (api)" "FAIL" $((SECONDS - start_time))
fi

# Step 8: build (api)
echo ""
echo ">>> [8/14] build (api): dotnet build apps/api/Taklifnoma.slnx -c Release --no-restore -warnaserror"
start_time=$SECONDS
if dotnet build apps/api/Taklifnoma.slnx -c Release --no-restore -warnaserror; then
  record_result "build (api)" "PASS" $((SECONDS - start_time))
else
  record_result "build (api)" "FAIL" $((SECONDS - start_time))
fi

# Step 9: test (api)
echo ""
echo ">>> [9/14] test (api): dotnet test apps/api/Taklifnoma.slnx -c Release --no-build"
start_time=$SECONDS
if dotnet test apps/api/Taklifnoma.slnx -c Release --no-build; then
  record_result "test (api)" "PASS" $((SECONDS - start_time))
else
  record_result "test (api)" "FAIL" $((SECONDS - start_time))
fi

# Step 10: format (api)
echo ""
echo ">>> [10/14] format (api): dotnet format apps/api/Taklifnoma.slnx --verify-no-changes --no-restore"
start_time=$SECONDS
if dotnet format apps/api/Taklifnoma.slnx --verify-no-changes --no-restore; then
  record_result "format (api)" "PASS" $((SECONDS - start_time))
else
  record_result "format (api)" "FAIL" $((SECONDS - start_time))
fi

# Step 11: licenses (nuget)
echo ""
echo ">>> [11/14] licenses (nuget)"
start_time=$SECONDS
if ! command -v nuget-license >/dev/null 2>&1; then
  echo "nuget-license tool not found on PATH. Install with: dotnet tool install -g nuget-license"
  record_result "licenses (nuget)" "SKIP" $((SECONDS - start_time))
else
  ALLOWED=$(node -e 'console.log(JSON.parse(fs.readFileSync(".github/license-allowlist.json", "utf8")).allowed.join(";"))')
  if nuget-license -i apps/api/Taklifnoma.slnx -t -a "$ALLOWED"; then
    record_result "licenses (nuget)" "PASS" $((SECONDS - start_time))
  else
    record_result "licenses (nuget)" "FAIL" $((SECONDS - start_time))
  fi
fi

# Step 12: compose
echo ""
echo ">>> [12/14] compose: docker compose config validation (dev & prod)"
start_time=$SECONDS
if docker compose -f deploy/docker-compose.dev.yml --env-file deploy/.env.example config --quiet && \
   docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env.prod.example config --quiet; then
  record_result "compose" "PASS" $((SECONDS - start_time))
else
  record_result "compose" "FAIL" $((SECONDS - start_time))
fi

# Step 13: secrets
echo ""
echo ">>> [13/14] secrets"
start_time=$SECONDS
if ! command -v gitleaks >/dev/null 2>&1; then
  echo "gitleaks tool not found on PATH. Install with: winget install Gitleaks.Gitleaks"
  record_result "secrets" "SKIP" $((SECONDS - start_time))
else
  if gitleaks git . --redact --no-banner; then
    record_result "secrets" "PASS" $((SECONDS - start_time))
  else
    record_result "secrets" "FAIL" $((SECONDS - start_time))
  fi
fi

# Step 14: hygiene
echo ""
echo ">>> [14/14] hygiene: commit attribution and tracked workspace file checks"
start_time=$SECONDS
hygiene_failed=0

attribution_count=$(git log --format=%B | grep -Eic 'co-authored|claude|gemini|anthropic|openai|copilot|generated (with|by)' || true)
if [ "$attribution_count" -ne 0 ]; then
  echo "Hygiene error: found $attribution_count forbidden attribution line(s) in git log"
  hygiene_failed=1
fi

forbidden_files=$(git ls-files | grep -Ei '(^|/)(AGENTS|CLAUDE|GEMINI)\.md$|\.claude/|\.gemini/' || true)
if [ -n "$forbidden_files" ]; then
  echo "Hygiene error: forbidden workspace file(s) tracked in git:"
  echo "$forbidden_files"
  hygiene_failed=1
fi

if [ "$hygiene_failed" -eq 0 ]; then
  record_result "hygiene" "PASS" $((SECONDS - start_time))
else
  record_result "hygiene" "FAIL" $((SECONDS - start_time))
fi

# Summary
echo ""
echo "============================================================"
echo "Verification Summary"
echo "============================================================"
printf "%-20s | %-6s | %s\n" "step" "status" "duration"
echo "------------------------------------------------------------"
for i in "${!STEPS[@]}"; do
  printf "%-20s | %-6s | %s\n" "${STEPS[$i]}" "${STATUSES[$i]}" "${DURATIONS[$i]}"
done
echo "------------------------------------------------------------"

if [ "$TOTAL_FAILED" -gt 0 ]; then
  echo "verify: FAILED"
  exit 1
else
  if [ "$TOTAL_SKIPPED" -gt 0 ]; then
    echo "verify: PASSED ($TOTAL_SKIPPED skipped)"
  else
    echo "verify: PASSED"
  fi
  exit 0
fi
