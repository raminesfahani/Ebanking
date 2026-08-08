# Integration event catalog

Integration events are immutable facts published after the producing transaction succeeds. The current contracts inherit the shared `IntegrationEvent` envelope, which supplies event identity and occurrence time. Consumers must tolerate duplicate delivery and ignore unknown fields.

| Event | Producer | Payload | Meaning |
| --- | --- | --- | --- |
| `UserRegisteredIntegrationEvent` | Identity | `UserId`, `Email` | A user registration completed. |
| `CustomerChangedIntegrationEvent` | Customer | `AggregateId`, `Action` | A customer aggregate changed. |
| `AccountChangedIntegrationEvent` | Account | `AggregateId`, `Action` | An account aggregate changed. |
| `LedgerChangedIntegrationEvent` | Ledger | `AggregateId`, `Action` | A ledger aggregate changed. |
| `PaymentChangedIntegrationEvent` | Payment | `AggregateId`, `Action` | A payment aggregate changed. |
| `CardChangedIntegrationEvent` | Card | `AggregateId`, `Action` | A card aggregate changed. |
| `LoanChangedIntegrationEvent` | Loan | `AggregateId`, `Action` | A loan aggregate changed. |
| `FxChangedIntegrationEvent` | FX | `AggregateId`, `Action` | An FX aggregate changed. |
| `NotificationChangedIntegrationEvent` | Notification | `AggregateId`, `Action` | A notification aggregate changed. |
| `FraudChangedIntegrationEvent` | Fraud | `AggregateId`, `Action` | A fraud aggregate changed. |
| `AuditChangedIntegrationEvent` | Audit | `AggregateId`, `Action` | An audit aggregate changed. |
| `StatementChangedIntegrationEvent` | Statement | `AggregateId`, `Action` | A statement aggregate changed. |

## Contract rules

- Event names and existing fields are backward-compatible within a version.
- Add a new event version for breaking semantic or schema changes.
- `AggregateId` identifies the changed domain aggregate; `Action` is the producer-defined transition name.
- Never include passwords, full card data, access tokens, or unnecessary personal data.
- Consumers record processed event IDs to provide idempotency.
- Producers should use a transactional outbox when publication must be atomic with database changes.
