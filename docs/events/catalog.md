# Integration event catalog

Integration events are immutable facts published **after** the producing transaction succeeds via the **transactional outbox** → Kafka. Consumers must tolerate duplicate delivery (inbox `EventId`) and ignore unknown fields.

| Topic | Event | Producer | Payload highlights |
| --- | --- | --- | --- |
| `ebanking.identity.user-registered` | `UserRegisteredIntegrationEvent` | Identity | `UserId`, `Email` |
| `ebanking.customer.changed` | `CustomerChangedIntegrationEvent` | Customer | `AggregateId`, `UserId`, `FullName`, `KycStatus`, `Action` |
| `ebanking.account.changed` | `AccountChangedIntegrationEvent` | Account | `AccountId`, `CustomerId`, `Currency`, `ProjectedBalance`, `Action` |
| `ebanking.ledger.changed` | `LedgerChangedIntegrationEvent` | Ledger | `JournalId`, `Reference`, `Lines[]`, `Action` |
| `ebanking.payment.changed` | `PaymentChangedIntegrationEvent` | Payment | `TransferId`, `Source`, `Destination`, `Amount`, `Currency`, `Rail`, `State`, `Action` |
| `ebanking.card.changed` | `CardChangedIntegrationEvent` | Card | `CardId`, `AccountId`, `MaskedPan`, `Status`, `Action` |
| `ebanking.fraud.changed` | `FraudChangedIntegrationEvent` | Fraud | `AssessmentId`, `TransferId`, `Score`, `Decision`, `Action` |
| `ebanking.loan.changed` | `LoanChangedIntegrationEvent` | Loan | `LoanId`, `CustomerId`, `Principal`, `Status`, `Action` |
| `ebanking.statement.changed` | `StatementChangedIntegrationEvent` | Statement | `LineId`, `AccountId`, `JournalId`, amounts, `Action` |
| `ebanking.audit.changed` | `AuditChangedIntegrationEvent` | Audit | `AggregateId`, `Actor`, `ActionName`, `Resource` |
| `ebanking.notification.changed` | `NotificationChangedIntegrationEvent` | Notification | `AggregateId`, `Recipient`, `Subject`, `Status` |
| `ebanking.fx.changed` | `FxChangedIntegrationEvent` | FX | `AggregateId`, `Action` |

Shared contracts live in `Ebanking.Contracts.Events`.

## Runtime consumers

| Consumer | Subscribes | Behavior |
| --- | --- | --- |
| Account | `ledger.changed` | Projects balance for GUID account lines |
| Statement | `ledger.changed` | Creates statement lines |
| Ledger | `payment.changed` (Posted) | Posts settlement journal |
| Fraud | `payment.changed` (RiskCheck) | Auto risk assessment |
| Payment | `fraud.changed` (Reject) | Fails transfer |
| Notification | `payment.changed` | Queues customer notification |
| Audit | most topics | Append-only audit mirror |

## Contract rules

- Event names and existing fields are backward-compatible within a version.
- Add a new event version for breaking semantic or schema changes.
- Never include passwords, full card data, or access tokens.
- Producers use a transactional outbox (`IOutboxWriter` + `OutboxProcessor`).
- Compose enables Kafka (`Kafka__Enabled=true`) with per-service `Kafka__GroupId`.
