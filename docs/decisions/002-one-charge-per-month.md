# ADR 002: One rent charge per lease per month

**Status:** Accepted

## Context

Monthly rent billing may run more than once, either because of retries, scheduled jobs or multiple application instances.

The system must prevent a lease from being charged twice for the same month.

## Decision

A unique database index on (lease, month) prevents duplicate rent charges.

## Options considered

- Check whether a charge exists before inserting.
- Use an application-level lock.
- Enforce uniqueness with a database constraint.

## Chosen

The database constraint.

It protects against duplicate billing even when the job runs twice or on two application replicas. An application-level check or in-memory lock cannot provide the same guarantee across multiple instances.

## Consequences

- A lease can have only one rent charge per month.
- The database guarantees uniqueness.
- A duplicate billing attempt raises a database error that the application must recognise and treat as already charged.
