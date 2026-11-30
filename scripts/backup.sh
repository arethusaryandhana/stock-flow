#!/usr/bin/env sh
# Creates a compressed PostgreSQL dump plus an archive of generated reports.
# Usage: scripts/backup.sh [backup-dir]   (default: ./backups). Schedule it with cron and
# copy the files off the server; prune old backups according to your retention policy.
set -eu

BACKUP_DIR="${1:-./backups}"
STAMP="$(date +%Y%m%d-%H%M%S)"
mkdir -p "$BACKUP_DIR"

compose() {
  docker compose -f docker-compose.prod.yml --env-file .env.production "$@"
}

compose exec -T stockflow-db sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" --format=custom' \
  > "$BACKUP_DIR/stockflow-db-$STAMP.dump"
compose exec -T stockflow-worker tar -C /app -czf - reports \
  > "$BACKUP_DIR/stockflow-reports-$STAMP.tar.gz"

echo "Backup saved: $BACKUP_DIR/stockflow-db-$STAMP.dump"
