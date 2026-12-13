# Product backlog

Updated on 14 December 2026.

| Epic | Stories, in priority order | Priority | Status |
|---|---|---|---|
| Correct ledger | Monthly rent, safe bank imports, tariff split, oldest charge first | Must | Implemented; automated tests passing |
| Rentals | Properties, units, leases, meter readings | Must | In progress |
| Money in | Cash payments, review queue | Must | Partially implemented |
| Statements | JSON and PDF statements | Must | To do |
| Delivery | Deployment, OpenAPI drift test | Must | To do |
| Stretch | Deposit settlement, arrears reminders | Could | To do |

## Progress notes

### Correct ledger
- Double-entry ledger implemented.
- Monthly rent billing implemented.
- Bank imports include duplicate protection.
- Electricity tariff calculation includes the 1 July tariff change.
- Automated test suite passes.

### Rentals
- Property creation endpoint tested.
- Unit creation endpoint tested.
- Lease creation endpoint tested.
- Invalid lease requests return 400 Bad Request.
- Conflicting lease creation returns 409 Conflict.
- Meter-reading persistence and electricity charge posting still need completion and verification.

### Money in
- Bank CSV import functionality implemented.
- Duplicate and overlapping import protection tested.
- Unclear payments are directed to a review queue.
- Cash payment recording and the complete review workflow remain outstanding.

### Remaining work
- Complete meter-reading functionality.
- Post electricity charges to the ledger.
- Implement JSON and PDF statements.
- Deploy the application.
- Add the OpenAPI drift test.
- Implement deposit settlement and arrears reminders.
