# Ebanking

Ebanking is a .NET 10 and Vue banking platform organized around domain-driven bounded contexts. An API gateway exposes the public HTTP surface, PostgreSQL databases isolate service data, and Kafka carries integration events. The double-entry Ledger context is the source of truth for monetary movement.

See the full documentation walkthrough in [docs/architecture-guide.md](docs/architecture-guide.md) (architecture, how the system works, and core processes). Also: [docs/README.md](docs/README.md), [architecture ADR](docs/adr/0001-architecture.md), and [event catalog](docs/events/catalog.md).

## Run with Docker Compose

Requirements: Docker with the Compose plugin.

```bash
docker compose -f deploy/compose/docker-compose.yml up --build
```

The gateway is available at `http://localhost:5080`; its health endpoint is `http://localhost:5080/health`. Stop and remove the stack with:

```bash
docker compose -f deploy/compose/docker-compose.yml down
```

The checked-in credentials and secrets are local-development examples only.

## Demo users

- Administrator: `admin@ebank.local` / `Admin123!`
- Customer: `customer@ebank.local` / `Customer123!`

These users are seeded by Identity on first startup. Log in through `POST /identity/login`.

## Event-driven money movement

Domain APIs publish integration events through a **transactional outbox** to **Kafka**. Consumers project balances, statements, audit, fraud checks, and payment settlement.

```powershell
powershell -File .\scripts\demo-transactions.ps1
```

See [docs/events/catalog.md](docs/events/catalog.md) and [scripts/replay-projections.md](scripts/replay-projections.md).

## Service ports

| Service | Port |
| --- | ---: |
| API Gateway | 5080 |
| Identity | 5101 |
| Customer | 5102 |
| Account | 5103 |
| Ledger | 5104 |
| Payment | 5105 |
| Card | 5106 |
| Loan | 5107 |
| FX | 5108 |
| Notification | 5109 |
| Fraud | 5110 |
| Audit | 5111 |
| Statement | 5112 |
| PostgreSQL | 5432 |
| Kafka | 9092 |
| Redis | 6379 |

## Frontend applications

Both Vue applications use `VITE_API_URL`, defaulting to `http://localhost:5080`.

```bash
cd src/apps/web-customer
npm install
npm run dev
```

In another terminal:

```bash
cd src/apps/web-admin
npm install
npm run dev -- --port 5174
```

Build either application with `npm run build`.

## Tests and verification

Run all .NET tests (domain + real Postgres integration flows):

```bash
dotnet test Ebanking.slnx
```

Real API/Postgres integration tests live in `tests/integration/Ebanking.CoreFlows.Integration.Tests` and use Testcontainers (`postgres:14-alpine` by default). They cover:

- Identity login/register against Postgres
- Account open with Iranian Sheba/IBAN
- Ledger balanced posting + balance query; unbalanced rejection
- Payment saga through `Completed`
- End-to-end deposit → transfer → ledger/projected balances

Requires Docker. Override the image with `EBANKING_TEST_PG_IMAGE` if needed.

```bash
dotnet test tests/integration/Ebanking.CoreFlows.Integration.Tests
```

Run the gateway smoke test (it skips when the gateway is unavailable):

```bash
cd tests/e2e
npm install
npx playwright install
npm test
```

Run the complete verification script, which tests .NET, builds both Vue applications, and validates Compose when Docker is available:

```powershell
.\scripts\verify-all.ps1
```

```bash
./scripts/verify-all.sh
```

## Kubernetes

The plain manifests use placeholder GHCR image names. Publish each service image, update the image references and example secrets, then apply:

```bash
kubectl apply -k deploy/k8s
```
