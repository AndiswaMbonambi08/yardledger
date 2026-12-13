using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Rentals;

namespace YardLedger.Infrastructure.Rentals;

public sealed class LeaseRegistration(LedgerDbContext db)
{
    // Returns false when the unit already has a lease for some of those dates.
    public async Task<bool> AddAsync(Lease lease, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Locking the unit makes a second request wait, so both cannot pass the check.
        await db.Units.FromSql($"""SELECT * FROM units WHERE "Id" = {lease.UnitId} FOR UPDATE""").ToListAsync(ct);

        var existing = await db.Leases.Where(x => x.UnitId == lease.UnitId).ToListAsync(ct);
        if (existing.Any(lease.Overlaps))
            return false;

        db.Leases.Add(lease);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
