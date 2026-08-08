# ADR 0002: Double-entry ledger is the monetary source of truth

- Status: Accepted
- Date: 2026-08-08

## Context

Directly updating account balances loses the reason for a change, makes reconciliation difficult, and can create money when partial operations occur. Financial movements require an auditable, balanced history.

## Decision

The Ledger context is the source of truth for posted monetary movement. Every journal contains at least two entries, and total debits equal total credits in one currency before posting. Posted journals are immutable; corrections use reversing and replacement journals.

Account balances and statements are derived projections. Payment, card, loan, and FX workflows request or cause ledger postings but do not independently assert authoritative balances.

Each posting carries stable business, correlation, and idempotency identifiers. Amounts use decimal `Money` values with explicit ISO 4217 currency codes. Cross-currency movement is represented as balanced legs in each currency with the applied rate recorded by the initiating workflow.

## Consequences

- Every balance is explainable from an append-only posting history.
- Reconciliation and audit can detect unbalanced or missing activity.
- Posting must be atomic inside the Ledger database.
- Projections may lag and must expose their freshness where material.
- Corrections add entries instead of mutating financial history.
