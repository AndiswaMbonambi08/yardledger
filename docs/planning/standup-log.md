# Standup log

Entries for 12 and 13 December were written afterwards from the commit history.

## 12 December

- Done: project setup, double-entry ledger and monthly billing.
- Blockers: Docker was not running, and port 8080 was in use.
- Resolution: stopped the RondiTrack containers and kept YardLedger on port 8080.

## 13 December

- Done: bank import, duplicate protection and tariff calculation.
- Database migrations added for bank imports and related functionality.
- Blocker: a commit landed on local main.
- Resolution: moved the work to the feature branch before pushing.

## 14 December

- Done:
  - Property creation endpoint implemented and tested.
  - Unit creation endpoint implemented and tested.
  - Lease creation endpoint implemented and tested.
  - Invalid lease requests return 400 Bad Request.
  - Conflicting lease creation returns 409 Conflict.
  - TestDatabase.cs added to support isolated test databases.
  - PostgreSQL integration tests completed successfully.

- Test results:
  - Build succeeded.
  - 17 tests passed.
  - 0 failed.
  - 0 skipped.

- Database migrations applied during testing:
  - InitialLedger
  - AddBankImports
  - AddRentalsAndReadings

- Git:
  - Branch: feat/rentals
  - Commit: 105518e
  - Message: test: share one Postgres container
  - Changes successfully pushed to GitHub.

- Next:
  - Complete meter-reading functionality.
  - Implement electricity charge posting.
  - Complete cash payment recording and payment review.
  - Continue with deployment and statements.

- Blockers: none recorded in the supplied test output.
