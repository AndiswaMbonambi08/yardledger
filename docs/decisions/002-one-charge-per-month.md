# 002: One rent charge per lease per month

**Decision:** A unique index on (lease, month) stops double billing.

**Options:** Check before inserting; a lock in the application; a database constraint.

**Chosen:** The constraint. It holds when the job runs twice or on two replicas, where a check or an in-memory lock does not.

**Cost:** A duplicate run raises a database error that the code must recognise and treat as already charged.
