using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Statements;

namespace YardLedger.Infrastructure.Statements;

public sealed class StatementReader(LedgerDbContext db)
{
    public async Task<Statement> ReadAsync(Guid leaseId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var rows = await db.JournalEntries.AsNoTracking()
            .Where(e => e.Date <= to
                && e.Lines.Any(l => l.LeaseId == leaseId && l.Account == Account.TenantReceivable))
            .Select(e => new LedgerRow(e.Id, e.Date, e.Description,
                e.Lines.Where(l => l.LeaseId == leaseId && l.Account == Account.TenantReceivable)
                    .Sum(l => l.AmountCents)))
            .ToListAsync(ct);

        return StatementBuilder.Build(from, to, rows);
    }
}
