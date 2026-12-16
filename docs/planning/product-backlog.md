# Product backlog

#### Updated on 14 December 2026.

|Epic|Stories, in priority order|Priority|Status|
|-|-|-|-|
|Correct ledger|Monthly rent, safe bank imports, tariff split, oldest charge first|Must|Implemented; automated tests passing|
|Rentals|Properties, units, leases, meter readings|Must|In progress|
|Money in|Cash payments, review queue|Must|Partially implemented|
|Statements|JSON and PDF statements|Must|To do|
|Delivery|Deployment, OpenAPI drift test|Must|To do|
|Stretch|Deposit settlement, arrears reminders|Could|To do|

## Progress notes

### Correct ledger

* Double-entry ledger implemented.
* Monthly rent billing implemented.
* Bank imports include duplicate protection.
* Electricity tariff calculation includes the 1 July tariff change.
* Automated test suite passes.

### Rentals

* Property creation endpoint tested.
* Unit creation endpoint tested.
* Lease creation endpoint tested.
* Invalid lease requests return 400 Bad Request.
* Conflicting lease creation returns 409 Conflict.
* Meter-reading persistence and electricity charge posting still need completion and verification.

### Money in

* Bank CSV import functionality implemented.
* Duplicate and overlapping import protection tested.
* Unclear payments are directed to a review queue.
* Cash payment recording and the complete review workflow remain outstanding.

### Remaining work

* Complete meter-reading functionality.
* Post electricity charges to the ledger.
* Implement JSON and PDF statements.
* Deploy the application.
* Add the OpenAPI drift test.
* Implement deposit settlement and arrears reminders.



#### Updated on 15 December 2026.



| Epic | Stories, in priority order | Priority | Status |

|---|---|---|---|

| Correct ledger | Monthly rent, safe bank imports, tariff split, oldest charge first | Must | Implemented; automated tests passing |

| Rentals | Properties, units, leases, tariffs, meter readings | Must | Implemented; automated tests passing |

| Money in | Bank upload, cash payments, review queue | Must | Implemented; automated tests passing |

| Statements | JSON and PDF statements | Must | To do |

| Delivery | Deployment, OpenAPI drift test | Must | To do |

| Stretch | Deposit settlement, arrears reminders | Could | To do |



## Progress notes



### Correct ledger



\* Double-entry ledger implemented.

\* Monthly rent billing implemented.

\* Bank imports include duplicate protection.

\* Electricity tariff calculation includes the 1 July tariff change.

\* Electricity charges post to the ledger, and rent and electricity are billed hourly.

\* Five billing runs at once charge rent and electricity once.

\* Automated test suite passes.



### Rentals



\* Property, unit and lease endpoints tested.

\* Invalid lease requests return 400 Bad Request.

\* Conflicting lease creation returns 409 Conflict.

\* Tariff and meter reading endpoints tested. A backwards reading returns 409.



### Money in



\* Bank CSV import implemented.

\* Duplicate and overlapping import protection tested.

\* Unclear payments are directed to a review queue.

\* Bank upload, cash payment and review queue endpoints tested.

\* An idempotency key stops a cash payment being recorded twice.

\* Two requests assigning the same review line at once post it once.



### Remaining work



\* Implement JSON and PDF statements.

\* Deploy the application.

\* Add the OpenAPI drift test.

\* Implement deposit settlement and arrears reminders.



#### Updated on 16 December 2026.



| Epic | Stories, in priority order | Priority | Status |

|---|---|---|---|

| Correct ledger | Monthly rent, safe bank imports, tariff split, oldest charge first | Must | Implemented; automated tests passing |

| Rentals | Properties, units, leases, tariffs, meter readings | Must | Implemented; automated tests passing |

| Money in | Bank upload, cash payments, review queue | Must | Implemented; automated tests passing |

| Statements | JSON and PDF statements | Must | Implemented; automated tests passing |

| Delivery | Deployment, OpenAPI drift test | Must | To do |

| Stretch | Deposit settlement, arrears reminders | Could | To do |



## Progress notes



### Statements



\* Statements are available as JSON and PDF for any date range.

\* The closing balance equals the sum of the tenant's ledger entries.

\* Payments are applied to the oldest charge first, and overpayments show as a credit.



### Remaining work



\* Deploy the application.

\* Add the OpenAPI drift test.

\* Implement deposit settlement and arrears reminders.

