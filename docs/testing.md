# Testing

## Layers

| Layer | Location | What it proves |
| --- | --- | --- |
| Domain unit | `src/services/*/*.Domain.Tests`, `Ebanking.SharedKernel.Tests` | Business invariants (ledger balance, IBAN, payment saga) |
| API + Postgres integration | `tests/integration/Ebanking.CoreFlows.Integration.Tests` | Real HTTP + EF Core + PostgreSQL via Testcontainers |
| Assembly smoke | `src/services/*/*.Integration.Tests` | Lightweight reference checks |
| E2E | `tests/e2e` | Gateway health when the stack is up |

## Running integration tests

Docker must be running. The fixture starts PostgreSQL with Testcontainers.

```bash
dotnet test tests/integration/Ebanking.CoreFlows.Integration.Tests
```

Optional: `EBANKING_TEST_PG_IMAGE=postgres:16`
