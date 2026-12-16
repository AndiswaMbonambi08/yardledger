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

\* Asked for: statements in JSON and PDF.

\* Kept: payments allocated to the oldest charge first, and a PDF written by hand with no package.

\* Rejected or corrected: the database tests I got timed out when many started at once on my laptop. They were changed to copy one migrated template database and to run fewer classes at a time.

