# Sprint backlog

**Sprint goal:** a ledger that stays right, deployed and proven.

**Sprint:** 12 to 17 December 2026.

**Updated:** 16 December 2026.

| # | As a | I want | Done when | Status |
|---|---|---|---|---|
| 1 | landlord | rent charged once a month | concurrent billing test passes | Done |
| 2 | landlord | to upload bank files safely | duplicate and overlap tests pass | Done |
| 3 | tenant | electricity split correctly on 1 July | hand-worked test passes | Done |
| 4 | landlord | to manage properties, units, leases and readings | endpoint tests pass | Done |
| 5 | tenant | electricity on my account | charge posts to the ledger | Done |
| 6 | landlord | the system online | public URL is healthy | To do |
| 7 | landlord | to record cash and resolve unclear payments | review queue can be cleared and cash payments recorded | Done |
| 8 | tenant | a statement in JSON and PDF | balance equals ledger entries | Done |
| 9 | landlord | to settle a deposit when a lease ends | itemised settlement test passes | To do |
| 10 | landlord | arrears reminders queued | no amounts appear in logs | To do |
| 11 | developer | a committed OpenAPI file | drift test passes in CI | To do |

## Test and implementation evidence

* The solution builds and 35 automated tests pass.
* Database tests run against PostgreSQL in Testcontainers. They share one container and copy a single      migrated template database.
* Billing, bank import, lease overlap, payment retries and review line assignment are each tested with requests made at the same time.
* A statement's closing balance is tested against the sum of the tenant's ledger entries.

## Git progress

* Branch: `feat/statements`
* Commit: `d2647f4`
* Commit message: `feat(statements): add JSON and PDF statements`
* Changes pushed to GitHub.

## 16 December progress

* Statements added in JSON and PDF. The closing balance equals the ledger total, and payments go to the oldest charge first.
* Database tests now copy one migrated template database, because starting many at once timed out.
* 35 automated tests pass.

## Remaining sprint work

* Deploy the application.
* Add the OpenAPI drift test.
* Implement deposit settlement.
* Implement arrears reminders.

## Definition of Done
A backlog item is considered done when:

* The functionality is implemented, with its validation and business rules.
* Automated tests pass and the solution builds.
* Database migrations are included where needed.
* Documentation is updated.
