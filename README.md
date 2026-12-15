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
Under `/api/v1`: properties, units, leases, tariffs, meter readings and billing runs. Errors are problem+json with a `correlationId`. Rent and electricity are also billed hourly in the background when run with Docker Compose.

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

## Bank file format
`date,description,amount`, with dates as `yyyy-MM-dd` and amounts in rands. Money out is ignored. A payment whose lease is unclear goes to the review queue.

## Decisions
See [docs/decisions](docs/decisions).

## Known limitations
- A period is only billed if one lease covers all of it, so take a meter reading when a tenant moves in.
- A replaced or reset meter is not supported.

## Not built yet
Bank upload and cash payment endpoints, review queue resolution, statements and deployment.
