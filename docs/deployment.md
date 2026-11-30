# Production deployment

This guide installs StockFlow on one Linux server with Docker. The stack in
`docker-compose.prod.yml` runs PostgreSQL, a one-shot migration step, the API, the background
worker, the web client, and Caddy. Caddy terminates HTTPS with an automatic Let's Encrypt
certificate and serves the web client and `/api` from the same origin.

`docker-compose.yml` is for local demos only. It runs in Development mode with demo data, demo
credentials, and Swagger. Do not expose it to the internet.

## Requirements

- Linux server with Docker Engine and the Compose plugin, 2 vCPU and 4 GB RAM as a minimum.
- A domain or subdomain whose DNS A/AAAA record points to the server.
- Inbound ports 80 and 443 open. PostgreSQL and the API are not published to the host.
- Optional: an SMTP account with STARTTLS for password recovery emails.

## First installation

1. Copy the configuration template and fill in every value:

   ```sh
   cp .env.production.example .env.production
   openssl rand -hex 32      # run three times: POSTGRES_PASSWORD,
                             # STOCKFLOW_MIGRATOR_PASSWORD, STOCKFLOW_APP_PASSWORD
   openssl rand -base64 48   # use for JWT_KEY
   ```

   Set `STOCKFLOW_DOMAIN`, the database password, `JWT_KEY`, and the first Admin account
   (`BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD`). The Admin password must have at least
   12 characters with upper case, lower case, a digit, and a symbol.

2. Build and start the stack:

   ```sh
   docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
   ```

   `stockflow-migrate` applies database migrations, creates the reference roles, and creates the
   first Admin when no active Admin exists. It then exits. The API and worker start only after it
   succeeds. If it fails, read its log:

   ```sh
   docker compose -f docker-compose.prod.yml --env-file .env.production logs stockflow-migrate
   ```

3. Open `https://<STOCKFLOW_DOMAIN>`, sign in as the Admin, and complete **Settings → Company
   profile** and **Settings → Inventory**.

4. Remove `BOOTSTRAP_ADMIN_PASSWORD` from `.env.production`. Later migrate runs never change an
   existing account.

## Updating to a new version

```sh
sh scripts/backup.sh
git pull
docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
```

Every `up` reruns `stockflow-migrate` before the new API and worker start. Migrations that were
already applied are skipped.

## Backups and restore

`scripts/backup.sh` writes a PostgreSQL custom-format dump and an archive of generated reports to
`./backups` (or the directory you pass). Schedule it daily, for example with cron:

```cron
30 1 * * * cd /opt/stock-flow && sh scripts/backup.sh /var/backups/stockflow >> /var/log/stockflow-backup.log 2>&1
```

Copy the backups to storage outside the server and delete old files according to your retention
policy. Test a restore regularly:

```sh
sh scripts/restore.sh /var/backups/stockflow/stockflow-db-YYYYMMDD-HHMMSS.dump
```

The restore script asks for confirmation, stops the API and worker, replaces the database contents,
and starts them again.

## Security notes

- StockFlow never connects as the PostgreSQL superuser. The API and worker use
  `stockflow_app`, which can only read and write rows. Schema changes run as
  `stockflow_migrator` in the migrate step. Both roles are created by
  `deploy/postgres-init/01-stockflow-roles.sh` when the database volume is first initialized;
  changing their passwords later requires `ALTER ROLE ... PASSWORD` inside PostgreSQL.
- Secrets are read only from `.env.production`, which git ignores. Use a unique `JWT_KEY` for
  every installation. Changing it signs out every user.
- The API trusts `X-Forwarded-For` and `X-Forwarded-Proto` only from the private compose network
  (`ForwardedHeaders__KnownNetworks`). Login rate limiting therefore applies per real client IP.
  If you put another load balancer in front of Caddy, add its address range to that setting.
- Every client IP may make 600 API requests per minute (`RateLimiting__PerClientRequestsPerMinute`
  on the API to change it), and login and password recovery are limited to 10 per minute. Raise
  the general limit if many users share one office IP address.
- Caddy sends HSTS, a Content-Security-Policy, and frame, referrer, and MIME-sniffing protection
  headers. The API and worker containers run as a non-root user.
- `/health` requires an authenticated request and is not used as a container health check.

## Running without the bundled Caddy

To use an existing reverse proxy, remove the `caddy` service and route `/api/*` to
`stockflow-api:8080` and everything else to `stockflow-web:80`. The proxy must serve HTTPS, because
the session cookie is `Secure`. Set `ForwardedHeaders__KnownNetworks` (CIDR list) or
`ForwardedHeaders__KnownProxies` (IP list) to the proxy's address, and copy the security headers
from `deploy/Caddyfile`.

## Upgrading an existing Docker demo volume

The API and worker images now run as a non-root user. A `stockflow_reports` volume created by an
older root-based image stays owned by root, so the worker cannot write reports to it. Recreate
that volume (generated report files are lost; database data is not affected):

```sh
docker compose down
docker volume rm stock-flow_stockflow_reports
docker compose up -d --build
```
