# Ebanking Platform — Architecture & Process Guide

This guide explains how the Ebanking platform is structured, how requests and money move through the system, and what each major process does.

---

## 1. Purpose

Ebanking is a modular core-banking style platform for:

- Customer digital banking (web)
- Bank staff / operations (admin web)
- Account lifecycle, double-entry ledger, transfers, cards, loans, FX, fraud, notifications, audit, and statements

It is designed as an **event-driven**, **domain-driven** microservice system with **PostgreSQL** (database-per-service) and **Kafka** for integration events. External payment networks (SWIFT / local Iran rails) are modeled as **ports with mock adapters** for safe local development and testing.

---

## 2. High-level architecture

```text
┌────────────────────┐   ┌────────────────────┐
│  web-customer      │   │  web-admin         │
│  (Vue 3)           │   │  (Vue 3)           │
└─────────┬──────────┘   └─────────┬──────────┘
          │ JWT                      │ JWT
          └───────────┬──────────────┘
                      ▼
              ┌───────────────┐
              │  API Gateway  │  YARP  :5080
              │  (reverse     │
              │   proxy)      │
              └───────┬───────┘
                      │
        ┌─────────────┼─────────────────────────┐
        ▼             ▼                         ▼
   Identity      Account / Ledger / Payment   …other services
   Customer      Card / Loan / FX / Fraud
                 Notification / Audit / Statement
        │             │                         │
        └─────────────┴───────────┬─────────────┘
                                  ▼
                    PostgreSQL (one DB per service)
                                  │
                         Outbox → Kafka (events)
```

### Design principles

| Principle | What it means here |
| --- | --- |
| Bounded contexts | Each banking capability is its own deployable service |
| Database per service | No shared tables across services |
| Sync for commands/queries | Clients use HTTP via the gateway when they need an immediate response |
| Async for cross-service facts | Services publish integration events to Kafka after successful commits |
| Ledger as source of truth | Posted money movement lives in Ledger; account balances are projections |
| Idempotency | Consumers and financial APIs must tolerate retries / duplicates |

---

## 3. Repository layout

```text
Ebanking/
├── src/
│   ├── apps/
│   │   ├── web-customer/          # Customer banking UI
│   │   └── web-admin/             # Operations console
│   ├── building-blocks/           # Shared technical kernels
│   ├── gateways/ApiGateway/       # YARP reverse proxy
│   └── services/
│       ├── identity/
│       ├── customer/
│       ├── account/
│       ├── ledger/
│       ├── payment/
│       ├── card/
│       ├── loan/
│       ├── fx/
│       ├── notification/
│       ├── fraud/
│       ├── audit/
│       └── statement/
├── deploy/
│   ├── compose/                   # Docker Compose
│   ├── docker/                    # Dockerfiles
│   └── k8s/                       # Kubernetes manifests
├── tests/
│   ├── integration/               # Real Postgres + API tests
│   └── e2e/                       # Playwright smoke
└── docs/                          # Architecture, ADRs, events
```

Each domain service follows the same layering:

```text
Api            → HTTP endpoints, auth, composition root
Application    → Commands / queries / handlers (orchestration)
Domain         → Aggregates, value objects, invariants
Infrastructure → EF Core, Postgres, outbox, Kafka adapters
```

---

## 4. Bounded contexts (services)

| Service | Port | Responsibility |
| --- | ---: | --- |
| **Identity** | 5101 | Users, roles, register/login, JWT, MFA code helper |
| **Customer** | 5102 | Customer profile & KYC-oriented lifecycle |
| **Account** | 5103 | Account open/close, IBAN/Sheba, projected balance |
| **Ledger** | 5104 | Double-entry journals (authoritative money) |
| **Payment** | 5105 | Transfer lifecycle / rails (Internal, SWIFT mock, Iran local) |
| **Card** | 5106 | Card issue / block / unblock |
| **Loan** | 5107 | Loan application, approve, disburse, repay |
| **FX** | 5108 | Rates and conversion |
| **Notification** | 5109 | Outbound notification queue (console/provider) |
| **Fraud** | 5110 | Risk assessment for transfers |
| **Audit** | 5111 | Immutable operational audit records |
| **Statement** | 5112 | Statement projections / retrieval |
| **API Gateway** | 5080 | Single public HTTP entrypoint |

### Building blocks

Shared libraries under `src/building-blocks`:

- **SharedKernel** — `Entity`, `AggregateRoot`, `Money`, `Iban` (incl. Iranian Sheba), `Result`, integration event base types
- **Application** — MediatR pipeline / validation behaviors
- **EventBus** — Kafka publisher / consumer host
- **Infrastructure** — Outbox / inbox / idempotency helpers
- **Observability** — Serilog, OpenTelemetry (can be disabled in tests), health checks

---

## 5. How a request flows

### 5.1 Authentication

```mermaid
sequenceDiagram
  participant UI as WebApp
  participant GW as ApiGateway
  participant ID as Identity

  UI->>GW: POST /identity/login
  GW->>ID: forward
  ID->>ID: validate user in Postgres
  ID-->>UI: accessToken JWT
  Note over UI: Subsequent calls send Authorization Bearer token
```

Demo users (seeded by Identity):

- Customer: `customer@ebank.local` / `Customer123!`
- Admin: `admin@ebank.local` / `Admin123!`

Protected endpoints on domain APIs require a valid JWT (`issuer/audience = ebanking`).

### 5.2 Routing through the gateway

Clients call **only** the gateway (`http://localhost:5080`). YARP matches path prefixes and forwards to the owning service, for example:

| Client path | Downstream service |
| --- | --- |
| `/identity/*` | Identity :5101 |
| `/customers/*` | Customer :5102 |
| `/accounts/*` | Account :5103 |
| `/ledger/*` | Ledger :5104 |
| `/payments/*` | Payment :5105 |
| `/cards/*` | Card :5106 |
| `/loans/*` | Loan :5107 |
| `/fx/*` | FX :5108 |
| `/notifications/*` | Notification :5109 |
| `/fraud/*` | Fraud :5110 |
| `/audit/*` | Audit :5111 |
| `/statements/*` | Statement :5112 |

---

## 6. Event-driven collaboration

Services do **not** share databases. When a business fact must be known elsewhere, the producer:

1. Commits its own Postgres transaction
2. Writes an **outbox** row in the same transaction (when wired)
3. An outbox processor publishes to **Kafka**
4. Consumers process events **idempotently** (inbox / processed-id tracking)

```mermaid
flowchart LR
  A[Service A DB commit] --> B[Outbox row]
  B --> C[Kafka topic]
  C --> D[Service B consumer]
  D --> E[Inbox check]
  E --> F[Update local model]
```

Integration event inventory: [events/catalog.md](events/catalog.md).

Kafka can be disabled locally with `Kafka:Enabled=false` (Compose defaults to this for simpler bring-up). Domain APIs still work over HTTP.

---

## 7. Money model (critical)

### Ledger is authoritative

- Every monetary movement is a **JournalEntry** with at least two **JournalLine**s.
- For each currency, **debits must equal credits** or posting is rejected.
- Posted journals are immutable; corrections use reversing entries.

### Account holds metadata + projection

- Account stores ownership, type, currency, IBAN/Sheba, and a **ProjectedBalance**.
- Projected balance is updated when workflows project deltas; it is not a substitute for the ledger history.

### Hybrid international + Iran

- Currencies use ISO 4217 (`USD`, `EUR`, `IRR`, …).
- IBAN validation supports international formats.
- Iranian Sheba generation/validation: `IR` + 2 check digits + 22-digit BBAN (26 characters total).
- Payment rails:
  - `Internal` — book transfer inside the bank
  - `SwiftMock` — international mock rail
  - `IranLocal` — local Iran rail simulator (not a live Shetab/Shaparak connection)

---

## 8. Core business processes

### 8.1 Onboarding (register → customer → account)

```mermaid
sequenceDiagram
  participant UI as CustomerWeb
  participant ID as Identity
  participant CU as Customer
  participant AC as Account

  UI->>ID: Register / Login
  ID-->>UI: JWT
  UI->>CU: Create / update customer profile KYC
  UI->>AC: Open account Currency Type
  AC->>AC: Generate IBAN or Sheba
  AC-->>UI: Account created
```

**Outcome:** A user can authenticate and hold one or more accounts with valid account numbers.

---

### 8.2 Deposit / credit posting (ledger)

```mermaid
sequenceDiagram
  participant Ops as AdminOrSystem
  participant LG as Ledger
  participant AC as Account

  Ops->>LG: POST balanced journal cash to customer
  LG->>LG: Validate debits equals credits
  LG->>LG: Mark Posted
  Ops->>AC: Project delta on account
  AC-->>Ops: Updated projected balance
```

**Rules:**

- Unbalanced journals fail.
- Ledger balance queries (`GET /ledger/balances/{accountId}`) summarize posted lines.

---

### 8.3 Transfer (payment saga)

Transfer is modeled as an explicit state machine in the Payment domain:

```text
Requested → RiskCheck → Reserved → Posted → Completed
                                         ↘ Failed (terminal)
```

HTTP progression (current API):

1. `POST /payments` — create transfer (`Requested`)
2. `POST /payments/{id}/advance` — step through RiskCheck → Reserved → Posted → Completed

```mermaid
sequenceDiagram
  participant UI as CustomerWeb
  participant Pay as Payment
  participant Fraud as Fraud
  participant LG as Ledger
  participant AC as Account

  UI->>Pay: Create transfer Source Dest Amount Rail
  Pay-->>UI: TransferId state Requested
  loop Advance saga
    UI->>Pay: advance
    Pay->>Pay: Requested to RiskCheck to Reserved to Posted to Completed
  end
  Note over Fraud: Risk assessment can run via API or Kafka consumer
  UI->>LG: Post transfer journal Source debit Dest credit
  UI->>AC: Project -amount on source and +amount on dest
```

**End-to-end money movement (as exercised by integration tests):**

1. Open source & destination accounts  
2. Post a deposit journal into the source account  
3. Project deposit onto source projected balance  
4. Create payment and advance saga to `Completed`  
5. Post transfer journal (source debit / destination credit)  
6. Project deltas on both accounts  
7. Verify ledger balances and projected balances match expectations  

---

### 8.4 Cards

```text
Issue card for account → Active
       │
       ├─ Block  → Blocked
       └─ Unblock → Active
```

Used by customer UI for card controls and by admin for operational actions.

---

### 8.5 Loans

```text
Application submitted
        → Approve (staff)
        → Disburse (creates funding obligation / downstream ledger posting in full workflows)
        → Installment payments
```

Admin console exposes an approval queue; customer UI shows loan status/payments.

---

### 8.6 Fraud review

Fraud evaluates transfer risk (amount, pattern, rules). High-risk items surface in the admin **Fraud** queue for investigation before funds are released in a full production workflow.

---

### 8.7 Notifications & audit

- **Notification:** queues messages (email/SMS/push providers are swappable; local default is a simple provider).
- **Audit:** append-only records of sensitive staff/system actions for compliance views in admin.

---

### 8.8 Statements

Statement service builds customer-facing statement views from projected activity (ledger/account facts). Admin/customer UIs list/export periods.

---

## 9. Frontends

### Customer app (`src/apps/web-customer`)

- Vue 3 + Vite + TypeScript + Tailwind + shadcn-style components
- Features: login, dashboard, accounts, transfers (rail picker), cards, loans, statements, settings
- i18n: English + فارسی (RTL)
- Talks to gateway with `VITE_API_URL` (default `http://localhost:5080`)

### Admin app (`src/apps/web-admin`)

- Same stack, operations-oriented UX
- Queues: KYC/customers, accounts, payment exceptions, fraud, loan approvals, audit, ledger explorer
- Staff login with admin demo user

---

## 10. Data & infrastructure topology

### Local (Docker Compose)

`deploy/compose/docker-compose.yml` starts:

- PostgreSQL, Kafka, Redis
- All microservices + gateway
- Customer UI `:5173`, Admin UI `:5174`

### Kubernetes

`deploy/k8s` provides namespace, config/secrets, Postgres/Kafka baselines, service Deployments/Services, Ingress, and HPA for gateway/payment.

### Observability

Each API exposes `/health` and can emit structured logs (Serilog) and OpenTelemetry traces/metrics. OTEL can be disabled in tests via `Ebanking:DisableOpenTelemetry`.

---

## 11. Testing strategy

| Layer | Location | Proves |
| --- | --- | --- |
| Domain unit tests | `*.Domain.Tests`, SharedKernel tests | Invariants (balanced ledger, IBAN, saga order) |
| Real integration | `tests/integration/Ebanking.CoreFlows.Integration.Tests` | HTTP + EF + PostgreSQL via Testcontainers |
| Smoke assembly tests | `*.Integration.Tests` under each service | Project wiring |
| E2E | `tests/e2e` | Gateway health when stack is up |

Run integration flows (Docker required):

```bash
dotnet test tests/integration/Ebanking.CoreFlows.Integration.Tests
```

Full verification:

```powershell
.\scripts\verify-all.ps1
```

---

## 12. Security model (current)

- Password credentials validated by ASP.NET Identity (Identity service)
- JWT bearer tokens for API authorization
- Role claims: `Customer`, `Teller`, `BackOffice`, `Compliance`, `Admin`
- Gateway is the public edge; services are internal in Compose/K8s networks
- Secrets in repo Compose/K8s files are **local-dev examples only**

---

## 13. What is intentionally mocked

To keep the platform complete, testable, and runnable without bank network access:

- SWIFT connectivity → `SwiftMock` rail
- Iran local clearing → `IranLocal` simulator
- Notification providers → console/simple adapters

The architecture uses **ports/adapters** so real connectors can replace mocks later without rewriting domain logic.

---

## 14. Quick start

```bash
# Full stack
docker compose -f deploy/compose/docker-compose.yml up --build

# Frontends (local dev)
cd src/apps/web-customer && npm install && npm run dev
cd src/apps/web-admin && npm install && npm run dev -- --port 5174

# Tests
dotnet test Ebanking.slnx
```

Gateway: `http://localhost:5080`  
Customer UI: `http://localhost:5173`  
Admin UI: `http://localhost:5174`

---

## 15. Related documents

- [Architecture overview](README.md)
- [ADR 0001 — DDD + event-driven services](adr/0001-architecture.md)
- [ADR 0002 — Ledger as monetary source of truth](adr/0002-ledger.md)
- [Integration event catalog](events/catalog.md)
- [Glossary](glossary.md)
- [Testing guide](testing.md)
