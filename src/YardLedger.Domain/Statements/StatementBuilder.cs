using YardLedger.Domain.Ledger;

namespace YardLedger.Domain.Statements;

// One tenant receivable amount from the ledger: positive is a charge, negative is a payment.
public sealed record LedgerRow(Guid EntryId, DateOnly Date, string Description, long AmountCents);

public sealed record StatementLine(
    DateOnly Date, string Description, long ChargeCents, long PaymentCents, long BalanceCents);

public sealed record ChargeStatus(
    DateOnly Date, string Description, long AmountCents, long PaidCents, long OutstandingCents);

public sealed record Statement(
    DateOnly From, DateOnly To, long OpeningBalanceCents, IReadOnlyList<StatementLine> Lines,
    long ClosingBalanceCents, IReadOnlyList<ChargeStatus> Charges, long CreditCents);

public static class StatementBuilder
{
    // A positive balance means the tenant owes money.
    public static Statement Build(DateOnly from, DateOnly to, IEnumerable<LedgerRow> rows)
    {
        if (to < from)
            throw new ArgumentException("The end date cannot be before the start date.");

        var all = rows.Where(r => r.Date <= to)
            .OrderBy(r => r.Date).ThenByDescending(r => r.AmountCents).ThenBy(r => r.EntryId)
            .ToList();

        var balance = all.Where(r => r.Date < from).Sum(r => r.AmountCents);
        var opening = balance;
        var lines = new List<StatementLine>();
        foreach (var row in all.Where(r => r.Date >= from))
        {
            balance += row.AmountCents;
            lines.Add(new StatementLine(row.Date, row.Description,
                Math.Max(row.AmountCents, 0), Math.Max(-row.AmountCents, 0), balance));
        }

        // Everything paid so far is applied to the oldest charge first.
        var charges = all.Where(r => r.AmountCents > 0).ToList();
        var paid = -all.Where(r => r.AmountCents < 0).Sum(r => r.AmountCents);
        var allocation = paid > 0
            ? PaymentAllocator.Allocate(paid, charges.Select(c => new OpenCharge(c.EntryId, c.Date, c.AmountCents)))
            : new AllocationResult(Array.Empty<Allocation>(), 0);

        var statuses = charges
            .Select(c =>
            {
                var paidOnCharge = allocation.Allocations.Where(a => a.ChargeId == c.EntryId).Sum(a => a.AmountCents);
                return new ChargeStatus(c.Date, c.Description, c.AmountCents, paidOnCharge, c.AmountCents - paidOnCharge);
            })
            .Where(c => c.Date >= from || c.OutstandingCents > 0)
            .ToList();

        return new Statement(from, to, opening, lines.AsReadOnly(), all.Sum(r => r.AmountCents),
            statuses.AsReadOnly(), allocation.UnallocatedCents);
    }
}
