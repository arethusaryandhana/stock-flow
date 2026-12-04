# Public demo

A public demo lets prospects try StockFlow without an account. It runs the production stack
(`docker-compose.demo.yml`) with two additions:

- **Sample data.** The migrate step loads a fictional wholesale business, CV Sumber Rejeki Grosir:
  24 products in 6 categories, 6 suppliers, 7 customers, and two months of purchasing and sales
  history. Every product's stock on hand equals the sum of its stock movements. Dates are relative
  to the moment of seeding, so the dashboard always shows sales for today. Open orders are left in
  every status to walk through approval, receiving, and sales completion.
- **Demo mode** (`Demo__Enabled=true`). Everyone shares the same accounts, so the API refuses any
  change that could lock other visitors out: password change, password recovery, profile and
  email change, sign-out of all sessions, and every change to users, roles, and permissions.
  Business data stays fully editable.

The web image is built with `VITE_DEMO_MODE=true`, which shows the demo accounts on the login page
and a demo banner in the app, and hides the change-password and forgot-password actions.

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@stockflow.local` | `StockFlow123!` |
| Manager | `manager@stockflow.local` | `StockFlow123!` |
| Staff | `staff@stockflow.local` | `StockFlow123!` |

These credentials are public by design. Never run the demo stack for a customer, and never set
`Demo__Enabled` or `SeedData__Demo` on a customer installation: the startup guard allows sample
data outside Development only together with demo mode, and demo mode locks account management.

## Install

Requirements are the same as [production](deployment.md): a Linux server with Docker Compose,
2 vCPU and 4 GB RAM, a DNS record for the demo domain, and ports 80 and 443 open. Use a server of
its own; the demo stack binds the same ports as a production stack.

```bash
cp .env.demo.example .env.demo   # fill in every value
docker compose -f docker-compose.demo.yml --env-file .env.demo up -d --build
```

## Reset the sample data

`scripts/demo-reset.sh` deletes the demo database and report volumes and starts the stack again,
which reloads fresh sample data. It takes about 15 seconds; visitors who are signed in at that
moment are sent back to the login page. Caddy keeps running, so TLS certificates are not
requested again. Schedule it hourly:

```bash
0 * * * * cd /opt/stock-flow && sh scripts/demo-reset.sh >> /var/log/stockflow-demo-reset.log 2>&1
```

## Update

```bash
git pull
docker compose -f docker-compose.demo.yml --env-file .env.demo build
sh scripts/demo-reset.sh
```
