# ADR 003: Recognising a bank line that was already imported

**Status:** Accepted

## Context

Bank statements may overlap when imported more than once. The system needs to recognise previously imported transactions without accidentally treating two genuine identical payments as one.

## Decision

Fingerprint each bank line using its date, amount, description and occurrence number within the file.

A unique database index enforces the fingerprint's uniqueness.

## Options considered

- Hash the whole file.
- Use only the date, amount and description.
- Add an occurrence number to the transaction fingerprint.

## Chosen

The occurrence number.

A file hash does not detect overlapping files. Without an occurrence number, two genuine identical payments on the same day could be treated as one transaction.

## Consequences

- Duplicate bank lines can be identified across overlapping imports.
- Genuine identical payments within one file remain distinguishable by their occurrence number.
- The approach assumes each file contains whole days.
- If one file is cut off between two identical payments and the next file contains only the second payment, that payment may be treated as a duplicate.
