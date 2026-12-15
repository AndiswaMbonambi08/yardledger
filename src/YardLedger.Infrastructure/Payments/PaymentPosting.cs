using Microsoft.EntityFrameworkCore;
using Npgsql;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Ledger;

namespace YardLedger.Infrastructure.Payments;

public enum CashResult { Recorded, AlreadyRecorded, KeyReused }

public enum AssignResult { Assigned, BankLineNotFound, LeaseNotFound, AlreadyAssigned }

public sealed class PaymentPosting(LedgerDbContext db)
{
    public async Task<CashResult> RecordCashAsync(
        Guid key, Guid leaseId, DateOnly date, long amountCents, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountCents);

        var existing = await Find(key, ct);
        if (existing is not null)
            return Compare(existing, leaseId, date, amountCents);

        var entry = JournalEntry.Post(date, "Cash payment",
            new JournalLine(Account.Cash, amountCents),
            new JournalLine(Account.TenantReceivable, -amountCents, leaseId));
        db.JournalEntries.Add(entry);
        db.CashPayments.Add(new CashPayment(key, leaseId, date, amountCents, entry.Id));

        try
        {
            await db.SaveChangesAsync(ct);
            return CashResult.Recorded;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            // A request with the same key got there first.
            db.ChangeTracker.Clear();
            var winner = await Find(key, ct);
            if (winner is null) throw;
            return Compare(winner, leaseId, date, amountCents);
        }
    }

    public async Task<AssignResult> AssignAsync(Guid bankLineId, Guid leaseId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var rows = await db.BankLines
            .FromSql($"""SELECT * FROM bank_lines WHERE "Id" = {bankLineId} FOR UPDATE""").ToListAsync(ct);
        var line = rows.FirstOrDefault();
        if (line is null)
            return AssignResult.BankLineNotFound;
        if (line.LeaseId is not null)
            return AssignResult.AlreadyAssigned;
        if (!await db.Leases.AnyAsync(x => x.Id == leaseId, ct))
            return AssignResult.LeaseNotFound;

        var entry = JournalEntry.Post(line.Date, "Bank payment",
            new JournalLine(Account.Bank, line.AmountCents),
            new JournalLine(Account.TenantReceivable, -line.AmountCents, leaseId));
        db.JournalEntries.Add(entry);
        line.Assign(leaseId, entry.Id);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return AssignResult.Assigned;
    }

    private Task<CashPayment?> Find(Guid key, CancellationToken ct) =>
        db.CashPayments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == key, ct);

    private static CashResult Compare(CashPayment payment, Guid leaseId, DateOnly date, long amountCents) =>
        payment.LeaseId == leaseId && payment.Date == date && payment.AmountCents == amountCents
            ? CashResult.AlreadyRecorded
            : CashResult.KeyReused;
}
