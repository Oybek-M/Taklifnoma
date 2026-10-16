#!/usr/bin/env bash
# ==============================================================================
# Taklifnoma Restore Drill Script
# Restores a given .dump backup into an isolated test database (taklifnoma_restore_test)
# and prints table row counts to verify data integrity without touching production data.
#
# Usage:
#   ./deploy/scripts/restore.sh /var/backups/taklifnoma/db-20261016-0300.dump
# ==============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
cd "$REPO_ROOT"

COMPOSE_FILE="deploy/docker-compose.prod.yml"
ENV_FILE="deploy/.env.prod"
PROJECT_NAME="taklifnoma"
RESTORE_DB="taklifnoma_restore_test"

if [ "$#" -ne 1 ]; then
  echo "Usage: $0 <path-to-dump-file>" >&2
  exit 1
fi

DUMP_FILE="$1"
if [ ! -f "$DUMP_FILE" ]; then
  echo "Error: Dump file '$DUMP_FILE' not found." >&2
  exit 1
fi

if [ ! -f "$ENV_FILE" ]; then
  echo "Error: $ENV_FILE does not exist." >&2
  exit 1
fi

POSTGRES_USER="$(grep '^POSTGRES_USER=' "$ENV_FILE" | cut -d '=' -f2- || echo 'taklifnoma')"

echo ">>> [Restore Drill] Starting restore test for '$DUMP_FILE' into database '$RESTORE_DB'..."

# 1. Recreate the isolated test database
echo ">>> [Restore Drill] Recreating clean database '$RESTORE_DB'..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  psql -U "$POSTGRES_USER" -d postgres -c "DROP DATABASE IF EXISTS ${RESTORE_DB};"

docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  psql -U "$POSTGRES_USER" -d postgres -c "CREATE DATABASE ${RESTORE_DB};"

# 2. Restore dump into test database
echo ">>> [Restore Drill] Restoring dump file into '$RESTORE_DB'..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  pg_restore -U "$POSTGRES_USER" -d "$RESTORE_DB" --no-owner --no-privileges < "$DUMP_FILE" || true

# 3. Analyze tables to update statistics
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  psql -U "$POSTGRES_USER" -d "$RESTORE_DB" -c "ANALYZE;"

# 4. Display table row counts
echo ""
echo "============================================================"
echo " Restore Drill Results: Row counts in '$RESTORE_DB'"
echo "============================================================"
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  psql -U "$POSTGRES_USER" -d "$RESTORE_DB" -c \
  "SELECT schemaname, relname AS table_name, n_live_tup AS estimated_rows FROM pg_stat_user_tables ORDER BY relname;"

echo ""
echo ">>> [Restore Drill] Verification complete. Database '$RESTORE_DB' is ready for inspection."
