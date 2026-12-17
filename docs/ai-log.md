# AI use log

## 12 December 2026

* Asked for: running the API with Docker Compose.
* Kept: the Compose setup with PostgreSQL.
* Rejected or corrected:

  * A suggestion to move the API to port 5080 because 8080 was in use. I stopped the other project's containers (RondiTrack) and kept 8080.

## 13 December 2026

* Asked for: bank file import and duplicate protection.
* Kept: line fingerprints with an occurrence number, a unique database index, and a review queue for unclear payments.
* Rejected or corrected:

  * Git steps assumed the feature branch did not exist yet, so a commit landed on local main. I moved it to the feature branch before pushing and confirmed main matched the remote.

## 15 December 2026

* Asked for: electricity charges on the ledger and a billing run.
* Kept: an hourly background job, with unique constraints so repeated runs charge once.

## 16 December 2026

* Asked for: statements in JSON and PDF.

* Kept: payments allocated to the oldest charge first, and a PDF written by hand with no package.

* Rejected or corrected: the database tests I got timed out when many started at once on my laptop. They were changed to copy one migrated template database and to run fewer classes at a time.

### Later on 16 December 2026

- Asked for: Azure deployment, OpenAPI contract testing, PDF verification, fresh-clone verification and documentation updates.
- Kept:
  - Docker image publication through GitHub Actions and deployment to Azure App Service.
  - A committed OpenAPI specification with an automated structural comparison.
  - A wider PDF description column and regression coverage.
  - An isolated Docker Compose project for fresh-clone verification.
- Rejected or corrected:
  - The initial Azure database creation command used the wrong database-name argument. I used `--name` instead.
  - The first contract comparison included environment-specific server addresses and failed. The comparison was adjusted to exclude that field.
  - Opening the PDF before reading its bytes caused a file-lock error. A later success message alone was not sufficient verification.
  - The fresh-clone startup initially reused the original PostgreSQL volume. I isolated the verification environment rather than deleting existing data.
- Verification: I ran the tests, checked the pull request results, inspected the API responses and reviewed the deployment output.


### API security

- Asked for: protection of the publicly accessible business API.
- Kept: operator API-key authentication, configuration-based credentials, OpenAPI security metadata and authentication tests.
- Rejected or corrected:
  - A full identity system was deferred because this demonstration has a single operator.
  - Docker startup failures were not treated as business logic failures. Integration verification was moved to GitHub Actions rather than disabling tests.


## 17 December 2026

- Asked for: database readiness checks, deposit settlement, background arrears reminders and final deployment verification.
- Kept:
  - Separate liveness and database readiness endpoints.
  - Deposit calculations using the existing ledger without posting an unverified refund.
  - A persistent reminder queue with a unique lease-and-month key.
  - Reminder records without financial amounts.
  - Integration tests and regenerated OpenAPI contracts.
- Rejected or corrected:
  - Deploying only through the moving latest image tag did not expose the new readiness route. I deployed the exact commit-specific image instead.
  - Docker infrastructure failures were not treated as application assertion failures. The affected tests were rerun rather than removed.
- Verification: I ran the targeted tests, checked GitHub CI, reviewed the migrations and verified the deployed application.
