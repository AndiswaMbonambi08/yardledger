# YardLedger
[![YardLedger CI](https://github.com/AndiswaMbonambi08/yardledger/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/AndiswaMbonambi08/yardledger/actions/workflows/ci.yml)

A backend API for managing backyard rentals, monthly rent, electricity charges and payments.

Money movements are recorded in a double-entry ledger rather than maintained as a separate tenant balance.

## Technology

- C# and .NET 10
- ASP.NET Core Minimal APIs
- Entity Framework Core and PostgreSQL 17
- Docker Compose
- xUnit and Testcontainers
- OpenAPI and Scalar
- GitHub Actions and GitHub Container Registry
- Azure App Service and Azure Database for PostgreSQL

## Live demo

- [API reference](https://yardledger-jrcby.azurewebsites.net/scalar)
- [Health endpoint](https://yardledger-jrcby.azurewebsites.net/health)
- [Database readiness](https://yardledger-jrcby.azurewebsites.net/health/ready)
- [OpenAPI specification](https://yardledger-jrcby.azurewebsites.net/openapi/v1.json)

This is a demonstration deployment using fictional data. Business endpoints require an operator API key. Health checks and API documentation remain publicly accessible.

## Run locally

Requirements: Docker Desktop and the .NET 10 SDK for running tests.

Create your local environment file. Keep the existing PostgreSQL password when reusing a database volume:

```powershell
if (-not (Test-Path .env)) {
    $localPassword = [guid]::NewGuid().ToString("N") + "Aa1"
    "POSTGRES_PASSWORD=$localPassword" | Set-Content .env -Encoding ASCII
}

if (-not (Select-String -Path .env -Pattern '^YARDLEDGER_API_KEY=[0-9a-fA-F]{64}$' -Quiet)) {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($bytes)
    $rng.Dispose()

    $localApiKey = [BitConverter]::ToString($bytes).Replace("-", "")
    $settings = @(Get-Content .env | Where-Object {
        $_ -notmatch '^YARDLEDGER_API_KEY='
    })

    ($settings + "YARDLEDGER_API_KEY=$localApiKey") |
        Set-Content .env -Encoding ASCII

    Remove-Variable bytes, localApiKey, settings
}
```

Start the application:

```powershell
docker compose up -d --build
```

Open:

- http://localhost:8080/scalar
- http://localhost:8080/health

Database migrations run on startup.

The `.env` file is ignored by Git. Keep the original password when reusing an existing PostgreSQL volume.

For an isolated installation, use a different Compose project name:

```powershell
docker compose -p yardledger-fresh up -d --build
```

Stop any other application using port 8080 first.

Stop the application with `docker compose stop`. Existing database volumes are retained.

## API authentication

All business endpoints under `/api/v1` require an `X-Api-Key` header. Enter the configured operator key in Scalar to execute requests.

Missing, incorrect or unconfigured credentials do not grant access. Keys must be kept outside Git. Hosted deployments must use HTTPS and configure `Security__ApiKey` through protected application settings.

## Health checks

- `GET /health` checks whether the API is running.
- `GET /health/ready` checks PostgreSQL connectivity.
- Readiness returns HTTP 503 if the database is unavailable.
- Both endpoints are accessible without an API key.

## Run the tests

With Docker Desktop running:

```powershell
dotnet restore YardLedger.slnx --locked-mode
dotnet test YardLedger.slnx
```

Integration tests use PostgreSQL through Testcontainers. Tests share a container but receive separate databases copied from a migrated template.

## Project structure

| Project | Responsibility |
|---|---|
| YardLedger.Domain | Ledger, payment allocation, rental and electricity business rules |
| YardLedger.Infrastructure | Database persistence, migrations, billing and statement queries |
| YardLedger.Api | HTTP endpoints, background billing and PDF statements |
| YardLedger.Tests | Unit, integration and API contract tests |

## Implemented functionality

- Properties, units and leases
- Prevention of overlapping leases
- Monthly rent billing
- Tariffs and electricity meter readings
- Electricity billing across tariff changes
- Double-entry journal entries
- Bank CSV imports and duplicate protection
- Manual review and assignment of unclear bank payments
- Idempotent cash payments
- Oldest-charge-first payment allocation
- JSON and PDF statements
- Hourly background billing
- Versioned OpenAPI contract and automated drift detection
- Operator API-key authentication
- Database readiness checks
- Itemised deposit settlements
- Persistent background arrears reminders

## API

Endpoints are grouped under `/api/v1`.

The committed [OpenAPI specification](openapi/v1.json) describes the API. Scalar provides an interactive reference.

The contract test compares the generated specification with the committed version, excluding environment-specific server addresses.

Errors use Problem Details with a correlation ID.

## Ledger and billing

Amounts are stored as integer cents.

Journal lines must sum to zero. Positive cents represent debits and negative cents represent credits.

Database uniqueness constraints protect against duplicate monthly rent charges and repeated bank imports.

Electricity usage and the first tariff block are shared by days when a reading period crosses a tariff change.

## Bank file format

Send the CSV as the body of `POST /api/v1/bank-imports` with content type `text/csv`.

Expected columns:

```csv
date,description,amount
2026-12-01,DEMOREF,500.00
```

Dates use `yyyy-MM-dd` and amounts are in rand. Money out is ignored.

Unclear payments are available through `GET /api/v1/bank-lines/review` and can be assigned using `POST /api/v1/bank-lines/{id}/assignment`.

## Cash payments

`POST /api/v1/leases/{id}/cash-payments` requires an `Idempotency-Key` header containing a GUID.

Repeating the same request with the same key does not record another payment.

## Statements

`GET /api/v1/leases/{id}/statement?from=2026-12-01&to=2026-12-31` returns JSON.

The corresponding `statement.pdf` endpoint returns a downloadable PDF.

A positive balance means the tenant owes money. Charges show how much has been paid, oldest charge first. Overpayments are shown as credit.

The PDF uses a plain fixed-width layout and requires no external PDF package or font file.

## Proof of correctness

| Behaviour | Automated proof |
|---|---|
| Repeated and overlapping bank imports do not duplicate payments | [BankImportTests](tests/YardLedger.Tests/Imports/BankImportTests.cs) |
| Concurrent monthly billing does not duplicate rent | [RentBillingTests](tests/YardLedger.Tests/Billing/RentBillingTests.cs) |
| A period crossing a tariff change is split correctly | [ElectricityCalculatorTests](tests/YardLedger.Tests/Electricity/ElectricityCalculatorTests.cs) |
| Unbalanced journal entries are refused | [JournalEntryTests](tests/YardLedger.Tests/Ledger/JournalEntryTests.cs) |
| Concurrent overlapping leases cannot both succeed | [RentalEndpointTests](tests/YardLedger.Tests/Rentals/RentalEndpointTests.cs) |
| Backwards meter readings are refused | [ElectricityEndpointTests](tests/YardLedger.Tests/Electricity/ElectricityEndpointTests.cs) |
| Concurrent billing runs do not duplicate rent and electricity charges | [BillingRunTests](tests/YardLedger.Tests/Billing/BillingRunTests.cs) |
| Unclear payments can be assigned once and cash payments are idempotent | [PaymentEndpointTests](tests/YardLedger.Tests/Payments/PaymentEndpointTests.cs) |
| Statement balances reconcile with ledger entries | [StatementEndpointTests](tests/YardLedger.Tests/Statements/StatementEndpointTests.cs) |
| Payments are allocated to the oldest charge first | [StatementBuilderTests](tests/YardLedger.Tests/Statements/StatementBuilderTests.cs) |
| The generated API contract matches the committed contract | [OpenApiContractTests](tests/YardLedger.Tests/Contracts/OpenApiContractTests.cs) |

## Delivery and verification

Final application revision: `e0da7ad`, verified on 17 December 2026.

- Automated tests: 49 passed, 0 failed, 0 skipped.
- GitHub Actions build, test and Docker image checks passed.
- The commit-specific container image was published to GitHub Container Registry and deployed to Azure.
- Both `/health` and `/health/ready` returned Healthy.
- The deployed OpenAPI specification contains 18 business API paths.
- Both stretch goals were implemented and tested.

Earlier release verification on 16 December included a fresh-clone build, 37 passing tests, isolated Docker Compose startup and a live demonstration using fictional rental and payment data.

Application verification:

- [Final CI run](https://github.com/AndiswaMbonambi08/yardledger/actions/runs/49934023061)
- [Final image publication](https://github.com/AndiswaMbonambi08/yardledger/actions/runs/49934230494)

## Documentation

- [Product backlog](docs/planning/product-backlog.md)
- [Sprint backlog](docs/planning/sprint-1-backlog.md)
- [Standup log](docs/planning/standup-log.md)
- [Architecture decisions](docs/decisions)
- [AI use log](docs/ai-log.md)
- [API security](docs/security.md)

## Deposit settlement

`POST /api/v1/leases/{leaseId}/deposit-settlement` calculates an itemised settlement for a lease that has reached its end date.

The operator supplies the actual deposit held and any additional deductions. Outstanding rent and electricity charges are read from the ledger.

The response includes:

- The agreed deposit and actual deposit held.
- Itemised outstanding charges and additional deductions.
- Total deductions.
- The refundable deposit amount.
- Any remaining amount due.
- Existing ledger credit.

All monetary values are expressed in integer cents. Repeating the calculation does not modify the ledger.

The endpoint calculates a settlement but does not transfer money or post a refund.

### Proof

- [Deposit settlement calculation tests](tests/YardLedger.Tests/Rentals/DepositSettlementTests.cs)
- [Deposit settlement integration test](tests/YardLedger.Tests/Rentals/DepositSettlementEndpointTests.cs)

## Arrears reminders

An hourly background worker identifies leases with overdue charges and queues reminders in PostgreSQL.

- Payments made today reduce outstanding arrears.
- New charges are not overdue on the day they are posted.
- A composite database key prevents duplicate reminders for a lease in the same South African calendar month.
- Reminder records contain only the lease identifier, month and queued date.
- Financial amounts are excluded from reminder payloads and worker messages.

Authenticated endpoints:

- `GET /api/v1/arrears-reminders` lists queued reminders.
- `POST /api/v1/arrears-reminder-runs` runs the reminder job manually.

The background worker is enabled by `Arrears__RunInBackground=true`.

Reminders are queued but are not delivered by SMS or email.

### Proof

- [Arrears reminder integration test](tests/YardLedger.Tests/Billing/ArrearsReminderTests.cs)

## Known limitations

- A reading period is billed only if one lease covers the entire period.
- Replaced or reset meters are not supported.
- Tariff calculations assume usage is evenly distributed over the reading period.
- Bank import fingerprints assume files contain complete days of transactions.
- PDF statements use a simple layout and may shorten long descriptions.
- Authentication uses a single operator API key. Individual accounts, roles and landlord-level data isolation are not implemented.

## Remaining work

Payment reversals remain future work.
