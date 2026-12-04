#!/usr/bin/env sh
# Restores the public demo to fresh sample data: drops the demo database and report volumes,
# then starts the stack again so the migrate step reloads the sample business with dates
# relative to now. The demo is unavailable for about a minute while this runs.
# Usage: scripts/demo-reset.sh   (run from the repository root, next to .env.demo)
# Schedule it hourly with cron, for example:
#   0 * * * * cd /opt/stock-flow && sh scripts/demo-reset.sh >> /var/log/stockflow-demo-reset.log 2>&1
set -eu

PROJECT=stockflow-demo

compose() {
  docker compose -f docker-compose.demo.yml --env-file .env.demo "$@"
}

echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) demo reset started"

# Caddy and the web container keep running, so TLS certificates are never requested again.
compose rm --stop --force stockflow-api stockflow-worker stockflow-migrate stockflow-db
docker volume rm "${PROJECT}_stockflow_db" "${PROJECT}_stockflow_reports"
compose up -d --no-build

echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) demo reset finished"
