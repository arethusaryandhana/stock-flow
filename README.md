# StockFlow

Production-oriented inventory, purchasing, sales, and reporting portfolio application. The API and background worker are separate processes while sharing Core, Application, and Infrastructure projects.

## Run the demo

Requirement: Docker Desktop with Compose. The Compose stack starts PostgreSQL and persists its
data in the `stockflow_db` Docker volume.

```bash
docker compose up --build
```

Open `http://localhost:5210`. In the Development environment, API documentation is publicly
available at `http://localhost:42380/swagger`. Health status at `http://localhost:42380/health`
requires a bearer token in the `Authorization` header.

Demo login: `admin@stockflow.local` / `StockFlow123!`. The sample business also has
`manager@stockflow.local` and `staff@stockflow.local` with the same password.

To host a public demo for prospects, with sample data, locked demo accounts, and an hourly reset,
see [docs/demo.md](docs/demo.md).

Set `VITE_API_URL` in `frontend/stockflow-web/.env` to the API URL as seen by the browser,
including `/api`. For a local override, set it in `frontend/stockflow-web/.env.local`.
After changing it, restart Vite or rebuild the Docker frontend with
`docker compose up -d --build stockflow-web`.

To develop the frontend with Vite, start the API with `docker compose up -d stockflow-api`,
then run `pnpm dev` from `frontend/stockflow-web`. Vite uses port `5210`, which must be free.

## Current implementation

- Clean Architecture boundaries and complete V1 domain model
- PostgreSQL EF Core model with foreign keys, safe delete behaviors, indexes, and seed data
- Bearer JWT authentication, server-side session revocation, role authorization, auth rate limiting, correlation IDs, structured logging, exception handling, CORS, health checks
- Fail-closed authorization: every endpoint requires authentication by default, with only login and password-recovery routes explicitly anonymous
- Dashboard and product/category/supplier/customer APIs, including permission-controlled master-data CRUD (soft delete)
- Responsive Vue 3 + TypeScript + Tailwind shell, login, actionable dashboard, product inventory table, operational purchasing and sales screens, plus permission-driven menus
- Purchase order lifecycle APIs (Draft, Submitted, Approved, Received, Cancelled) with paginated search/filtering and atomic goods receipt updates for inventory and movement audit
- Sales order lifecycle APIs (Draft, Confirmed, Processing, Completed, Cancelled) with paginated search/filtering and atomic stock deduction on completion
- Report page and authenticated request/status/download APIs backed by an idle-friendly worker and PostgreSQL `FOR UPDATE SKIP LOCKED` queue claims
- Per-user notification center with unread state, ownership checks, report-ready events, deduplicated low-stock alerts, and account-synced delivery/category/sound/refresh preferences
- Account and security settings for profile updates, password changes, role visibility, and server-side revocation of every active session
- Display and regional settings for language, theme, time zone, date and number formats, and a shared default table page size
- Permission-controlled inventory settings for product defaults, effective global low-stock warnings, and optional negative-stock transactions
- Permission-controlled company profile for business identity, contacts, primary currency, and report/document branding
- User management for account creation, role assignment, active status, password reset, and last-admin protection
- Role management and menu/action access matrix with protected built-in roles and database-backed authorization
- Access history for user, role, and permission changes, with password contents excluded and role permissions tested in CI
- Immutable, permission-controlled audit history for business entities, including actor and safe before/after field values without authentication secrets
- Database constraints and row locking for concurrent inventory adjustments, goods receipts, and sales completion
- Automated unit/integration tests and GitHub Actions CI for backend, PostgreSQL concurrency, and frontend builds
- Separate Docker Compose containers for web, API, worker, and PostgreSQL

## Next slices

Additional report types, email delivery for general notifications, and broader end-to-end browser coverage.

## Run tests

Backend unit tests run without external services:

```bash
dotnet test backend/StockFlow.sln
```

Frontend access contracts can be checked with `pnpm test:access` from
`frontend/stockflow-web`; `pnpm build` also checks Vue and TypeScript.

PostgreSQL integrity tests activate when `STOCKFLOW_TEST_CONNECTION` points to a disposable
database whose name contains `test`. The test suite recreates that database. CI supplies
`stockflow_tests` automatically.

```powershell
$env:STOCKFLOW_TEST_CONNECTION = "Host=localhost;Port=5432;Database=stockflow_tests;Username=postgres;Password=postgres;Pooling=false"
dotnet test backend/StockFlow.sln
```

## Production configuration

For a complete server installation with HTTPS, the migration step, the first Admin account, and
backups, follow [docs/deployment.md](docs/deployment.md) and use `docker-compose.prod.yml`.
`docker compose up` with the default file is for local demos only.

Production does not auto-migrate or seed demo data. Run migrations with
`dotnet StockFlow.WebAPI.dll migrate`, which also creates the first Admin from
`Bootstrap__AdminEmail` and `Bootstrap__AdminPassword` when no active Admin exists. Behind a reverse
proxy, set `ForwardedHeaders__KnownNetworks` (CIDR list) or `ForwardedHeaders__KnownProxies` so rate
limiting sees real client addresses. Supply `ConnectionStrings__Database`, a unique
`Jwt__Key` of at least 32 bytes, an HTTPS `WebOrigin`, a shared `ReportStorage` path, and an optional
`Notifications__LowStockIntervalMinutes` (default `5`) through deployment
secrets/environment variables. Password recovery also requires `PasswordReset__Smtp__Host`,
`PasswordReset__Smtp__Port` (STARTTLS, usually `587`), `PasswordReset__Smtp__Username`,
`PasswordReset__Smtp__Password`, and `PasswordReset__Smtp__FromAddress`. Store SMTP credentials
in deployment secrets; without valid mail settings the recovery endpoint returns `503` for all
addresses. The worker needs write access to report storage while the API only needs read access for
downloads.
JWTs are valid for 8 hours by default; override this with `Jwt__LifetimeMinutes` when a different
lifetime is required (maximum `480` minutes). Service clients may send tokens through the
`Authorization: Bearer <token>` header. The browser client uses an HttpOnly secure cookie, and
"Remember me" keeps that cookie until its JWT expires without extending the token lifetime.
Run EF migrations as a controlled release step. `Database__ApplyMigrations`, `SeedData__Demo`, and
`PasswordReset__ExposeResetToken` should remain `false` in production.
The access-history permission is added by migration `20260918090000_AddAccessHistoryPermission`.

See [architecture](docs/architecture.md) for design rules and status.
