#!/bin/sh
# Runs once, when the PostgreSQL volume is first initialized.
# Creates two least-privilege login roles instead of letting StockFlow use the superuser:
#   - migrator: owns the database and its schemas/tables; used only by the migrate step.
#   - app:      data access only (SELECT/INSERT/UPDATE/DELETE); used by the API and worker.
# A SQL injection or leaked app credential therefore cannot drop tables, read other
# databases, or run superuser functions such as COPY ... PROGRAM.
set -eu

: "${STOCKFLOW_MIGRATOR_PASSWORD:?STOCKFLOW_MIGRATOR_PASSWORD is required}"
: "${STOCKFLOW_APP_PASSWORD:?STOCKFLOW_APP_PASSWORD is required}"

psql -v ON_ERROR_STOP=1 \
  --username "$POSTGRES_USER" \
  --dbname "$POSTGRES_DB" \
  --set migrator_password="$STOCKFLOW_MIGRATOR_PASSWORD" \
  --set app_password="$STOCKFLOW_APP_PASSWORD" \
  --set db_name="$POSTGRES_DB" <<'SQL'
CREATE ROLE stockflow_migrator LOGIN PASSWORD :'migrator_password'
  NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION;
CREATE ROLE stockflow_app LOGIN PASSWORD :'app_password'
  NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION;

-- The migrator owns the database, so it can create schemas and the trusted pg_trgm extension.
ALTER DATABASE :"db_name" OWNER TO stockflow_migrator;
REVOKE ALL ON DATABASE :"db_name" FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE :"db_name" TO stockflow_app;
ALTER SCHEMA public OWNER TO stockflow_migrator;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO stockflow_app;

-- Everything the migrator creates later is usable, but not alterable, by the app role.
ALTER DEFAULT PRIVILEGES FOR ROLE stockflow_migrator
  GRANT USAGE ON SCHEMAS TO stockflow_app;
ALTER DEFAULT PRIVILEGES FOR ROLE stockflow_migrator
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO stockflow_app;
ALTER DEFAULT PRIVILEGES FOR ROLE stockflow_migrator
  GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO stockflow_app;
ALTER DEFAULT PRIVILEGES FOR ROLE stockflow_migrator
  GRANT EXECUTE ON FUNCTIONS TO stockflow_app;
SQL
