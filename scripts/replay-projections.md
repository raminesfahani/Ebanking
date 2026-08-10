# Replay projections from Kafka

Kafka stores integration events with 7-day retention (Compose `kafka-init`). Domain aggregate databases are **not** fully rebuilt from Kafka; **projections** can be replayed:

| Projection | Service | Source topic |
| --- | --- | --- |
| Account `projectedBalance` | Account | `ebanking.ledger.changed` |
| Statement lines | Statement | `ebanking.ledger.changed` |
| Audit trail | Audit | most `ebanking.*.changed` topics |
| Notifications | Notification | `ebanking.payment.changed` |
| Fraud assessments | Fraud | `ebanking.payment.changed` (RiskCheck) |
| Ledger settlement journals | Ledger | `ebanking.payment.changed` (Posted) |

## Steps (Compose)

1. Stop consumers (or entire stack):

```bash
docker compose -f deploy/compose/docker-compose.yml stop account statement audit notification fraud ledger
```

2. Truncate projection tables (example for statement + inbox):

```bash
docker compose -f deploy/compose/docker-compose.yml exec postgres \
  psql -U ebanking -c "TRUNCATE TABLE \"StatementLine\", \"InboxMessage\" CASCADE;" ebanking_statement
```

Repeat similar truncates for account inbox (do **not** truncate `BankAccount` rows unless you also reset balances to 0), audit, notification as needed.

3. Reset consumer group offsets to earliest:

```bash
docker compose -f deploy/compose/docker-compose.yml exec kafka \
  /opt/kafka/bin/kafka-consumer-groups.sh --bootstrap-server kafka:9092 \
  --group ebanking-statement --reset-offsets --to-earliest --all-topics --execute
```

Repeat for `ebanking-account`, `ebanking-audit`, `ebanking-notification`, `ebanking-fraud`, `ebanking-ledger` as required.

4. Start services again and wait for catch-up.

## Notes

- Outbox rows already marked `ProcessedOn` are not republished; replay uses **Kafka topic retention**, not the outbox table.
- Settlement journals use a deterministic reference `TRF-{transferId}` so replaying Posted events is idempotent.
- Inbox tables (`InboxMessage`) provide per-service idempotency on `EventId`.
