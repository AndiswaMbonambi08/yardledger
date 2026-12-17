# Product backlog

Last updated: 17 December 2026

## Product goal

Help landlords managing backyard rentals track rent, electricity charges and payments through a reliable ledger.

The priority is financial correctness, repeatable billing and traceable tenant balances.

## Backlog

| Item | Priority | Acceptance criteria | Status |
|---|---|---|---|
| Double-entry ledger | Must have | Reject journal entries whose lines do not balance | Done |
| Monthly rent | Must have | A lease is charged only once per month, including concurrent billing runs | Done |
| Bank imports | Must have | Repeated and overlapping imports do not duplicate payments | Done |
| Electricity tariffs | Must have | Correctly calculate usage across a tariff change | Done |
| Rental management | Must have | Create properties, units and leases and reject overlapping leases | Done |
| Meter readings | Must have | Record readings and reject backwards readings | Done |
| Electricity billing | Must have | Post electricity charges to the ledger without duplication | Done |
| Background billing | Must have | Run billing automatically and safely on repeated execution | Done |
| Payment review | Must have | Unclear payments can be reviewed and assigned to a lease once | Done |
| Cash payments | Must have | Retrying a payment with the same idempotency key does not duplicate it | Done |
| Statements | Must have | JSON and PDF statements show balances and oldest-charge-first allocation | Done |
| API contract | Must have | Commit the OpenAPI specification and detect contract drift in CI | Done |
| Deployment | Must have | Provide a working deployed API and a successful health response | Done |
| Deposit settlement | Stretch | Produce an itemised settlement with automated tests | Done |
| Arrears reminders | Stretch | Queue reminders without exposing financial amounts in logs | Done |
| API security | Additional | Reject missing and invalid operator API keys | Done |
| Database readiness | Additional | Return 503 if PostgreSQL is unavailable | Done |
| Payment reversals | Future | Correct a payment through a reversing journal entry | To do |

## Release evidence

The application was verified from a fresh clone with 37 passing tests. Docker Compose startup, the deployed health endpoint and OpenAPI availability were also checked.

Both stretch goals were subsequently completed. Final CI passed all 49 tests, and the deployed API exposed 18 paths with healthy liveness and readiness checks.
