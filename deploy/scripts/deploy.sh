#!/usr/bin/env bash
# ==============================================================================
# Production Deploy Script for Taklifnoma
# Runs on the VPS by Oybek. Never run automatically or from AI.
# Usage:
#   ./deploy/scripts/deploy.sh            # Standard deploy
#   ./deploy/scripts/deploy.sh --rollback # Rollback to previous image tags
# ==============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
cd "$REPO_ROOT"

COMPOSE_FILE="deploy/docker-compose.prod.yml"
ENV_FILE="deploy/.env.prod"
PROJECT_NAME="taklifnoma"

if [ ! -f "$ENV_FILE" ]; then
  echo "Error: $ENV_FILE does not exist. Copy deploy/.env.prod.example to $ENV_FILE and fill in secrets." >&2
  exit 1
fi

# ------------------------------------------------------------------------------
# Rollback Mode
# ------------------------------------------------------------------------------
if [ "${1:-}" = "--rollback" ]; then
  echo ">>> [Rollback] Rolling back to :prev image tags..."
  docker tag taklifnoma-api:prev taklifnoma-api:latest 2>/dev/null || { echo "Error: taklifnoma-api:prev not found" >&2; exit 1; }
  docker tag taklifnoma-public:prev taklifnoma-public:latest 2>/dev/null || { echo "Error: taklifnoma-public:prev not found" >&2; exit 1; }

  docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" up -d
  echo ">>> [Rollback] Containers restarted with previous images."

  echo ">>> [Rollback] Reloading Nginx..."
  nginx -t && systemctl reload nginx
  echo ">>> [Rollback] Completed successfully."
  exit 0
fi

# ------------------------------------------------------------------------------
# Deploy Steps
# ------------------------------------------------------------------------------

# 1. Pull latest code
echo ">>> [1/8] Pulling latest git commits..."
git pull --ff-only

# 2. Run backup before any changes
echo ">>> [2/8] Creating pre-deploy database and media backup..."
bash "$SCRIPT_DIR/backup.sh"

# 3. Preserve previous images for rollback
echo ">>> [3/8] Tagging current images as :prev for rollback safety..."
docker tag taklifnoma-api:latest taklifnoma-api:prev 2>/dev/null || true
docker tag taklifnoma-public:latest taklifnoma-public:prev 2>/dev/null || true

# 4. Build containers
echo ">>> [4/8] Building Docker images..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" build

# 5. Apply database migrations
echo ">>> [5/8] Running database migrations..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" run --rm api --migrate

# 6. Start / restart services
echo ">>> [6/8] Starting services..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" -p "$PROJECT_NAME" up -d

# 7. Health check polling (up to 60s)
echo ">>> [7/8] Waiting for API readiness check (/health/ready)..."
READY=0
for i in $(seq 1 30); do
  if curl -sf http://127.0.0.1:5310/health/ready >/dev/null 2>&1; then
    READY=1
    echo "API is healthy and ready!"
    break
  fi
  echo "Waiting for API... ($i/30)"
  sleep 2
done

if [ "$READY" -ne 1 ]; then
  echo "Error: API failed to become ready within 60 seconds." >&2
  echo "Check logs with: docker compose -f $COMPOSE_FILE --env-file $ENV_FILE -p $PROJECT_NAME logs api" >&2
  exit 1
fi

# 8. Build Studio SPA and copy to Nginx root
echo ">>> [8/8] Building Studio SPA in throwaway Node 24 container..."
mkdir -p /var/www/taklifnoma/studio

docker run --rm \
  -v "$REPO_ROOT":/app \
  -w /app \
  node:24-slim \
  sh -c "corepack enable && pnpm install --frozen-lockfile && pnpm --filter @taklifnoma/studio generate"

STUDIO_BUILD_DIR="$REPO_ROOT/apps/studio/.output/public"
if [ ! -d "$STUDIO_BUILD_DIR" ]; then
  STUDIO_BUILD_DIR="$REPO_ROOT/apps/studio/dist"
fi

rsync -av --delete "$STUDIO_BUILD_DIR/" /var/www/taklifnoma/studio/

echo ">>> Reloading Nginx..."
nginx -t && systemctl reload nginx

echo ""
echo "============================================================"
echo " Taklifnoma production deployment finished successfully!"
echo "============================================================"
