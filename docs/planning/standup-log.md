# Standup log

Entries for 12 and 13 December were written afterwards from the commit history.



## 12 December

* Done: project setup, double-entry ledger and monthly billing.
* Blockers: Docker was not running, and port 8080 was in use.
* Resolution: stopped the RondiTrack containers and kept YardLedger on port 8080.



## 13 December

* Done: bank import, duplicate protection and tariff calculation.
* Database migrations added for bank imports and related functionality.
* Blocker: a commit landed on local main.
* Resolution: moved the work to the feature branch before pushing.



## 14 December

* Done:

  * Property, unit and lease endpoints. Invalid leases return 400 and overlapping leases return 409.
  * Tariff and meter reading endpoints. A backwards reading returns 409.
  * Integration tests now share one PostgreSQL container, with a database per test.
  * Tests: 21 passed, 0 failed.
* Blockers: none.
* Next:

  * Post electricity charges to the ledger and add the billing job.
  * Deploy.
  * Cash payments and the review queue.
  * Statements.
* Blockers: none recorded in the supplied test output.



## 15 December

* Done: electricity charges posted to the ledger and an hourly billing run. 23 tests passed.
* Blockers: none.
* Next: deployment, payments and statements.



## 16 December 2026

* Done: JSON and PDF statements. 35 tests passed.

* Blockers: three database tests timed out when many started at once. Fixed with a shared template database.

* Next: deployment, OpenAPI drift test, then the stretch goals.

### Later on 16 December 2026

- Done:
  - Published the container image to GitHub Container Registry and deployed the API to Azure.
  - Added the committed OpenAPI contract and automated drift test in PR #11.
  - Corrected truncated electricity descriptions in PDF statements in PR #12.
  - Verified the live API using fictional rental and payment data.
  - Completed fresh-clone verification: 37 tests passed, 0 failed, 0 skipped.
  - Confirmed the local and deployed API expose the same 15 paths.
  - Checked historical Compose password settings and confirmed environment variable references were used.
- Blockers and resolutions:
  - Azure PostgreSQL region and resource availability issues required adjusting the deployment.
  - The first OpenAPI comparison failed because server addresses differed between environments. The test now excludes that field.
  - The fresh clone reused an existing PostgreSQL volume with a different password. An isolated Compose project resolved the problem without deleting the original volume.
- Next:
  - Final documentation review and submission preparation.
  - Stretch goals remain deferred.
