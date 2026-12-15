using Microsoft.EntityFrameworkCore;

namespace YardLedger.Infrastructure.Billing;

public sealed record BillingResult(int RentCharges, int ElectricityCharges);

public sealed class BillingRun(LedgerDbContext db, TimeProvider clock)
{
    public async Task<BillingResult> RunAsync(CancellationToken ct = default)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        var first = new DateOnly(today.Year, today.Month, 1);

        var leases = await db.Leases.AsNoTracking().ToListAsync(ct);
        var charged = await db.BillingCharges.Where(c => c.Month == first).Select(c => c.LeaseId).ToListAsync(ct);
        var tariffs = await db.Tariffs.AsNoTracking().ToListAsync(ct);

        var rent = new RentBilling(db);
        var rentCharges = 0;
        foreach (var lease in leases.Where(l => l.IsActiveOn(first) && !charged.Contains(l.Id)))
            if (await rent.ChargeAsync(lease.Id, first.Year, first.Month, ct))
                rentCharges++;

        var electricity = new ElectricityBilling(db);
        var electricityCharges = 0;
        foreach (var lease in leases)
        {
            var readings = await db.MeterReadings.AsNoTracking()
                .Where(r => r.UnitId == lease.UnitId).OrderBy(r => r.ReadOn).ToListAsync(ct);

            // Each pair of readings is one period. The lease must cover all of it.
            foreach (var (from, to) in readings.Zip(readings.Skip(1)))
                if (lease.IsActiveOn(from.ReadOn) && lease.IsActiveOn(to.ReadOn.AddDays(-1))
                    && await electricity.ChargeAsync(lease.Id, from, to, tariffs, ct))
                    electricityCharges++;
        }

        return new BillingResult(rentCharges, electricityCharges);
    }
}
