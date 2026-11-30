#!/usr/bin/env sh
# Restores a dump created by scripts/backup.sh. This REPLACES the current database contents.
# Objects are recreated as stockflow_migrator so the app role keeps its default privileges.
# Usage: scripts/restore.sh backups/stockflow-db-YYYYMMDD-HHMMSS.dump
set -eu

DUMP="${1:?usage: scripts/restore.sh <dump-file>}"

compose() {
  docker compose -f docker-compose.prod.yml --env-file .env.production "$@"
}

printf 'This will overwrite the StockFlow database with %s. Type "restore" to continue: ' "$DUMP"
read -r answer
[ "$answer" = "restore" ] || { echo "Cancelled."; exit 1; }

compose stop stockflow-api stockflow-worker
compose exec -T stockflow-db sh -c \
  'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists --no-owner --role=stockflow_migrator' < "$DUMP"
compose up -d stockflow-api stockflow-worker
echo "Restore finished."
