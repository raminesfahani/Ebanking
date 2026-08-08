# Ebanking architecture

Ebanking is a domain-oriented banking platform built as independently deployable .NET services. Clients call the API gateway, which routes requests to bounded contexts. Each service owns its application, domain, infrastructure, database, and tests.

**Start here for a full walkthrough:** [Architecture & Process Guide](architecture-guide.md) — system structure, request flows, money model, and end-to-end business processes.

## System shape

```text
Customer/Admin Vue apps
          |
      API Gateway
          |
 identity | customer | account | payment | card | loan | fx
          | ledger   | notification | fraud | audit | statement
          |
   PostgreSQL per service
          |
     Kafka event bus
```

The gateway is the public HTTP boundary. PostgreSQL persistence is isolated by database. Kafka integration events communicate completed business facts between services without sharing domain models. The ledger is the authoritative record of monetary movement; account balances are projections of posted ledger entries.

## Bounded contexts

- **Identity:** users, roles, authentication, and tokens.
- **Customer:** customer profiles and lifecycle.
- **Account:** bank account lifecycle and balance views.
- **Ledger:** journals, debit/credit entries, and posting.
- **Payment:** payment initiation and processing.
- **Card:** card lifecycle and controls.
- **Loan:** lending lifecycle.
- **FX:** currency rates and conversion.
- **Notification:** customer communications.
- **Fraud:** risk signals and fraud decisions.
- **Audit:** immutable operational audit trail.
- **Statement:** customer statement generation and retrieval.

## Building blocks

`src/building-blocks` contains shared primitives, application abstractions, Kafka integration, observability, and infrastructure helpers. Shared code stays technical or universally financial; bounded-context business rules remain local.

## Operations

- Local stack: `deploy/compose/docker-compose.yml`
- Container build: `deploy/docker/Dockerfile`
- Kubernetes: `deploy/k8s/kustomization.yaml`
- Verification: `scripts/verify-all.ps1` or `scripts/verify-all.sh`
- End-to-end smoke test: `tests/e2e`

See the ADRs for architectural decisions and `events/catalog.md` for the integration contract inventory.
