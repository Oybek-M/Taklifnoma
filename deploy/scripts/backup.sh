#!/usr/bin/env bash
# ==============================================================================
# Taklifnoma Daily Backup Script
# Backs up PostgreSQL database dump (-Fc) and media volume tarball.
# Keeps 14 days of backups.
#
# Recommended cron job (runs daily at 03:00 AM):
#   0 3 * * * /var/www/taklifnoma/repo/deploy/scripts/backup.sh >> /var/log/taklifnoma-backup.log 2>&1
# ==============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
cd "$REPO_ROOT"

COMPOSE_FILE="deploy/docker-compose.prod.yml"
ENV_FILE="deploy/.env.prod"
PROJECT_NAME="taklifnoma"
BACKUP_DIR="/var/backups/taklifnoma"
TIMESTAMP="$(date +'%Y%m%d-%H%M')"

mkdir -p "$BACKUP_DIR"

if [ ! -f "$ENV_FILE" ]; then
  echo "Error: $ENV_FILE does not exist." >&2
  exit 1
fi

# Load database credentials from env file
POSTGRES_USER="$(grep '^POSTGRES_USER=' "$ENV_FILE" | cut -d '=' -f2- || echo 'taklifnoma')"
POSTGRES_DB="$(grep '^POSTGRES_DB=' "$ENV_FILE" | cut -d '=' -f2- || echo 'taklifnoma')"

DB_DUMP_FILE="$BACKUP_DIR/db-${TIMESTAMP}.dump"
MEDIA_TAR_FILE="$BACKUP_DIR/media-${TIMESTAMP}.tar.gz"

echo ">>> [Backup] Starting backup at $(date)..."

# 1. Dump database using pg_dump custom format (-Fc)
echo ">>> [Backup] Dumping database $POSTGRES_DB to $DB_DUMP_FILE..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" exec -T db \
  pg_dump -U "$POSTGRES_USER" -Fc "$POSTGRES_DB" > "$DB_DUMP_FILE"

# 2. Archive media volume using throwaway alpine container
echo ">>> [Backup] Archiving media volume to $MEDIA_TAR_FILE..."
docker run --rm \
  -v "${PROJECT_NAME}_taklifnoma_media":/media:ro \
  -v "$BACKUP_DIR":/backup \
  alpine tar -czf "/backup/media-${TIMESTAMP}.tar.gz" -C /media .

# 3. Retention policy: prune backups older than 14 days
echo ">>> [Backup] Cleaning up backups older than 14 days..."
find "$BACKUP_DIR" -name "db-*.dump" -type f -mtime +14 -delete
find "$BACKUP_DIR" -name "media-*.tar.gz" -type f -mtime +14 -delete

echo ">>> [Backup] Completed successfully at $(date)."
echo "Database dump: $DB_DUMP_FILE ($(du -h "$DB_DUMP_FILE" | cut -f1))"
echo "Media archive: $MEDIA_TAR_FILE ($(du -h "$MEDIA_TAR_FILE" | cut -f1))"
