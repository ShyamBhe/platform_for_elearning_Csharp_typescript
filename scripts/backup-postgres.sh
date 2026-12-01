#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(git rev-parse --show-toplevel)"
cd "$ROOT_DIR"
BACKUP_DIR="${BACKUP_DIR:-$ROOT_DIR/backups}"
TIMESTAMP="$(date -u +%Y%m%dT%H%M%SZ)"
BACKUP_FILE="$BACKUP_DIR/courseway-$TIMESTAMP.dump"

umask 077
mkdir -p "$BACKUP_DIR"
docker compose -f docker-compose.prod.yml exec -T db pg_dump -U lms -d lms -Fc > "$BACKUP_FILE"
printf 'Database backup created: %s\n' "$BACKUP_FILE"
