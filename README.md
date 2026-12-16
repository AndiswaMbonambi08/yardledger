# YardLedger

Rent and electricity ledger API for backyard landlords.

## Run it
1. Copy `.env.example` to `.env` and set a password.
2. Run `docker compose up -d --build`. Database migrations run on start.
3. Open http://localhost:8080/scalar

## Test it
Docker must be running, because database tests use Testcontainers.

`dotnet test YardLedger.slnx`

## How it is organised
- `src/YardLedger.Domain`: ledger, lease, import and tariff rules, with no database code
- `src/YardLedger.Infrastructure`: EF Core, PostgreSQL, billing, imports and registrations
- `src/YardLedger.Api`: endpoints, DTOs and error handling
- `tests/YardLedger.Tests`: rule, API and database tests

## API
Under `/api/v1`: properties, units, leases, tariffs, meter readings, bank imports, cash payments, statements and billing runs. Errors are problem+json with a `correlationId`. Rent and electricity are also billed hourly in the background when run with Docker Compose.

## The hard problem
The ledger stays right through repeated or overlapping bank imports, repeated billing runs and tariff changes.

## Proof
| Claim | Test |
|---|---|
| Importing a file again, or an overlapping file, leaves balances unchanged | [BankImportTests](tests/YardLedger.Tests/Imports/BankImportTests.cs) |
| Ten billing runs at once charge a month once | [RentBillingTests](tests/YardLedger.Tests/Billing/RentBillingTests.cs) |
| A period crossing 1 July is charged at both tariffs, split by days | [ElectricityCalculatorTests](tests/YardLedger.Tests/Electricity/ElectricityCalculatorTests.cs) |
| An unbalanced journal entry is refused | [JournalEntryTests](tests/YardLedger.Tests/Ledger/JournalEntryTests.cs) |
| Two overlapping leases sent at once create only one | [RentalEndpointTests](tests/YardLedger.Tests/Rentals/RentalEndpointTests.cs) |
| A meter reading that runs backwards is refused | [ElectricityEndpointTests](tests/YardLedger.Tests/Electricity/ElectricityEndpointTests.cs) |
| Five billing runs at once charge rent and electricity once | [BillingRunTests](tests/YardLedger.Tests/Billing/BillingRunTests.cs) |
| An unclear bank payment waits in the review queue and can be assigned to a lease once | [PaymentEndpointTests](tests/YardLedger.Tests/Payments/PaymentEndpointTests.cs) |
| A cash payment sent twice with the same Idempotency-Key is recorded once | [PaymentEndpointTests](tests/YardLedger.Tests/Payments/PaymentEndpointTests.cs) |
| A statement's closing balance equals the sum of the tenant's ledger entries | [StatementEndpointTests](tests/YardLedger.Tests/Statements/StatementEndpointTests.cs) |
| Payments are shown against the oldest charge first, with the amount worked out by hand | [StatementBuilderTests](tests/YardLedger.Tests/Statements/StatementBuilderTests.cs) |

## Bank file format
Send the CSV as the body of `POST /api/v1/bank-imports` with content type `text/csv`, up to 1 MB.
`date,description,amount`, with dates as `yyyy-MM-dd` and amounts in rands. Money out is ignored. A payment whose lease is unclear goes to the review queue, shown by `GET /api/v1/bank-lines/review`, and is cleared with `POST /api/v1/bank-lines/{id}/assignment`.

## Cash payments
`POST /api/v1/leases/{id}/cash-payments` needs an `Idempotency-Key` header holding a GUID. Sending the same request again returns the original result without recording a second payment.

## Statements
`GET /api/v1/leases/{id}/statement?from=2026-12-01&to=2026-12-31` returns JSON, and `statement.pdf` with the same query returns a PDF. A positive balance means the tenant owes money. Each charge shows how much of it has been paid, oldest charge first, and any overpayment is shown as a credit.

The PDF is a plain one-font document written by the app, so it needs no package or font file. It is not styled.

## Decisions
See [docs/decisions](docs/decisions).

## Known limitations
- A period is only billed if one lease covers all of it, so take a meter reading when a tenant moves in.
- A replaced or reset meter is not supported.

## Not built yet
Reversing a wrong payment, deposit settlement, arrears reminders, deployment, and the OpenAPI drift test.