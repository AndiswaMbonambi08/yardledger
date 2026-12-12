# YardLedger

Rent and electricity ledger API for backyard landlords.

## Run it
1. Copy `.env.example` to `.env` and set a password.
2. Run `docker compose up -d --build`.
3. Open http://localhost:8080/scalar

## Test it
`dotnet test YardLedger.slnx`

## The hard problem
The ledger stays right through repeated or overlapping bank imports, repeated billing runs and tariff changes.

## Proof
No claims yet. Each one will link to a test.
