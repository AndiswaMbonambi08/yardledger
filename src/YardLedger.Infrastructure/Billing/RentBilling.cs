using Microsoft.EntityFrameworkCore;
using Npgsql;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Ledger;

namespace YardLedger.Infrastructure.Billing;

public sealed class RentBilling(LedgerDbContext db)
{
    // Returns false when there is nothing to charge or the month is already charged.
    public async Task<bool> ChargeAsync(Guid leaseId, int year, int month, CancellationToken ct = default)
    {
        var first = new DateOnly(year, month, 1);
        var lease = await db.Leases.SingleAsync(x => x.Id == leaseId, ct);
        if (!lease.IsActiveOn(first))
            return false;

        var entry = JournalEntry.Post(first, $"Rent {first:yyyy-MM}",
            new JournalLine(Account.TenantReceivable, lease.RentCents, lease.Id),
            new JournalLine(Account.RentIncome, -lease.RentCents));

        db.JournalEntries.Add(entry);
        db.BillingCharges.Add(new BillingCharge(lease.Id, first, lease.RentCents, entry.Id));

        try
        {
            // One transaction: the charge and its entry are saved together or not at all.
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: LedgerDbContext.OneChargePerMonth
        })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
