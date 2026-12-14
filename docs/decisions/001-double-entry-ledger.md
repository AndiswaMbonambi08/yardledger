# ADR 001: Double-entry ledger

**Status:** Accepted

## Context

The system needs to record rent charges, payments and other financial movements accurately. Stored balances can become inconsistent with transaction history if they are updated incorrectly.

## Decision

Every money movement is recorded as a journal entry whose lines add up to zero.

Positive cents are debits, and negative cents are credits.

## Options considered

- Store a balance per tenant.
- Maintain a single list of charges and payments.
- Use a double-entry ledger.

## Chosen

Double entry.

A balance is always calculated from the journal lines, so it cannot drift independently from the transaction history.

## Consequences

- Financial movements have a consistent audit trail.
- Journal entries must balance before they are accepted.
- More database rows and application code are required.
- Mistakes are corrected with a reversing entry instead of editing the original entry.
