#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 || ! -f "$1" ]]; then
  printf 'Usage: bash scripts/restore-postgres.sh path/to/backup.dump\n' >&2
  exit 2
fi
BACKUP_FILE="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"

printf 'This replaces matching database objects with data from:\n  %s\n' "$1"
read -r -p 'Type RESTORE to continue: ' CONFIRM
if [[ "$CONFIRM" != "RESTORE" ]]; then
  printf 'Restore cancelled.\n'
  exit 1
fi

ROOT_DIR="$(git rev-parse --show-toplevel)"
cd "$ROOT_DIR"
docker compose -f docker-compose.prod.yml exec -T db \
  pg_restore -U lms -d lms --clean --if-exists --no-owner < "$BACKUP_FILE"
printf 'Database restore completed.\n'
