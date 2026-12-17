# Sprint 1 backlog

**Sprint:** 12-17 December 2026

**Last updated:** 17 December 2026

## Sprint goal

Deliver a working rental ledger API with reliable billing, payment handling and statements, supported by automated tests.

## Sprint items

| Item | Acceptance criteria | Status |
|---|---|---|
| Monthly rent billing | Concurrent billing runs charge each lease once per month | Done |
| Bank imports | Duplicate and overlapping files are handled safely | Done |
| Tariff calculation | A reading period crossing 1 July is calculated correctly | Done |
| Rental management | Property, unit, lease, tariff and reading endpoints work | Done |
| Electricity billing | Electricity charges are posted to the ledger once | Done |
| Deployment | Hosted API is accessible and healthy | Done |
| Payment handling | Cash payments and unclear bank payments are handled without duplication | Done |
| Statements | JSON and PDF statements reconcile with the ledger | Done |
| Deposit settlement | Itemised settlement with automated tests | Done |
| Arrears reminders | Reminders queued without logging financial amounts | Done |
| OpenAPI contract | Committed specification checked for drift in CI | Done |

## Verification

- Earlier fresh-clone verification: 37 automated tests passed.
- Final CI: 49 automated tests passed.
- No failed or skipped tests.
- Fresh clone built and ran successfully using an isolated Docker Compose project.
- CI build, test and Docker image checks passed.
- Container image publication completed successfully.
- Azure health endpoint returned Healthy.
- Local and deployed API path lists matched.

## Remaining before submission

- Review and merge the final documentation.
- Prepare and rehearse the demonstration.

Both stretch goals are complete. No further development is required for submission.
