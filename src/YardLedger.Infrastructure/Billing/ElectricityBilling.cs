using Microsoft.EntityFrameworkCore;
using Npgsql;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Electricity;
using YardLedger.Domain.Ledger;

namespace YardLedger.Infrastructure.Billing;

public sealed class ElectricityBilling(LedgerDbContext db)
{
    // Returns false when there is nothing to charge or the period is already charged.
    public async Task<bool> ChargeAsync(Guid leaseId, MeterReading from, MeterReading to,
        IReadOnlyList<Tariff> tariffs, CancellationToken ct = default)
    {
        if (!tariffs.Any(t => t.EffectiveFrom <= from.ReadOn))
            return false;
        if (await db.ElectricityCharges.AnyAsync(
                c => c.LeaseId == leaseId && c.FromDate < to.ReadOn && c.ToDate > from.ReadOn, ct))
            return false;

        var kwh = to.Kwh - from.Kwh;
        var cents = ElectricityCalculator.Calculate(from.ReadOn, to.ReadOn, kwh, tariffs).Sum(s => s.AmountCents);
        if (cents == 0)
            return false;

        var entry = JournalEntry.Post(to.ReadOn, $"Electricity {from.ReadOn:yyyy-MM-dd} to {to.ReadOn:yyyy-MM-dd}",
            new JournalLine(Account.TenantReceivable, cents, leaseId),
            new JournalLine(Account.ElectricityIncome, -cents));

        db.JournalEntries.Add(entry);
        db.ElectricityCharges.Add(new ElectricityCharge(leaseId, from.ReadOn, to.ReadOn, kwh, cents, entry.Id));

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: LedgerDbContext.OneElectricityChargePerPeriod
        })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
