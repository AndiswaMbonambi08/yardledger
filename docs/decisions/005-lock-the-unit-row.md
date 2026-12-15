# 005: Locking the unit row to stop overlapping leases



\*\*Decision:\*\* Before adding a lease or a meter reading, lock the unit's row in the database, then check the rules and save in the same transaction.



\*\*Options:\*\* Check and then insert; an in-memory lock; a database exclusion constraint; lock the unit row.



\*\*Chosen:\*\* Lock the unit row. A second request for the same unit waits, then sees the first one's data. Requests for other units are not slowed down.



\*\*Cost:\*\* It uses a PostgreSQL feature, so another database would need a different approach. An exclusion constraint on date ranges would be stricter, but it needs an extension and is harder to explain.

