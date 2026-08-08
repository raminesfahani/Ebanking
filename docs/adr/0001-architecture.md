# ADR 0001: Domain-driven, event-driven service architecture

- Status: Accepted
- Date: 2026-08-08

## Context

Banking capabilities have different rules, data ownership, scaling characteristics, and audit requirements. A single shared data model would tightly couple releases and allow one context to bypass another context's invariants.

## Decision

Use domain-driven design to split the platform into bounded contexts exposed as independently deployable .NET services. Each context uses application, domain, and infrastructure layers and owns a PostgreSQL database.

Use synchronous HTTP through the API gateway for client requests and queries requiring an immediate result. Publish completed business facts as Kafka integration events for cross-context workflows. Consumers must be idempotent because Kafka provides at-least-once delivery in normal operating configurations.

Shared building blocks contain cross-cutting primitives and infrastructure only. Services do not read or write another service's database.

## Consequences

- Teams can evolve and deploy bounded contexts independently.
- Database ownership makes invariants and access boundaries explicit.
- Kafka reduces temporal coupling and supports replayable integrations.
- Distributed workflows are eventually consistent and require idempotency, correlation, retry, and observability.
- Operations must manage more deployable units, databases, and event contracts.
- Contract changes must remain backward compatible or be versioned.
