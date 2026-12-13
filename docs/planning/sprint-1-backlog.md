# Sprint backlog

**Sprint goal:** a ledger that stays right, deployed and proven.

**Sprint:** 12 to 17 December 2026.

**Updated:** 14 December 2026.

| # | As a | I want | Done when | Status |
|---|---|---|---|---|
| 1 | landlord | rent charged once a month | concurrent billing test passes | Done |
| 2 | landlord | to upload bank files safely | duplicate and overlap tests pass | Done |
| 3 | tenant | electricity split correctly on 1 July | hand-worked test passes | Done |
| 4 | landlord | to manage properties, units, leases and readings | endpoints work and reading functionality is verified | In progress |
| 5 | tenant | electricity on my account | charge posts to the ledger | To do |
| 6 | landlord | the system online | public URL is healthy | To do |
| 7 | landlord | to record cash and resolve unclear payments | review queue can be cleared and cash payments recorded | In progress |
| 8 | tenant | a statement in JSON and PDF | balance equals ledger entries | To do |
| 9 | landlord | to settle a deposit when a lease ends | itemized settlement test passes | To do |
| 10 | landlord | arrears reminders queued | no amounts appear in logs | To do |
| 11 | developer | a committed OpenAPI file | drift test passes in CI | To do |

## Test and implementation evidence

The following was verified during the latest test run:

- .NET 10 solution build succeeded.
- 17 automated tests passed.
- 0 tests failed.
- 0 tests skipped.
- PostgreSQL Testcontainers used for integration testing.
- The following migrations were applied:
  - InitialLedger
  - AddBankImports
  - AddRentalsAndReadings
- Property creation returned 201 Created.
- Unit creation returned 201 Created.
- Invalid lease creation returned 400 Bad Request.
- Successful lease creation returned 201 Created.
- Conflicting lease creation returned 409 Conflict.

## Git progress

- Branch: `feat/rentals`
- Commit: `105518e`
- Commit message: `test: share one Postgres container`
- Changes successfully pushed to GitHub.

## Remaining sprint work

- Complete and verify meter-reading functionality.
- Implement electricity charge posting.
- Complete cash payment recording and payment review.
- Deploy the application.
- Implement JSON and PDF statements.
- Implement deposit settlement.
- Implement arrears reminders.
- Add the OpenAPI drift test.

## Definition of Done

A backlog item is considered done when:

- The required functionality is implemented.
- Relevant validation and business rules are applied.
- Automated tests pass.
- Database migrations are included where required.
- The solution builds successfully.
- Relevant documentation is updated.
