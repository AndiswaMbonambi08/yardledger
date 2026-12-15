using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Electricity;

namespace YardLedger.Infrastructure.Electricity;

public sealed class ReadingRegistration(LedgerDbContext db)
{
    // Returns false when the number does not fit between the readings before and after it.
    public async Task<bool> AddAsync(MeterReading reading, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Units.FromSql($"""SELECT * FROM units WHERE "Id" = {reading.UnitId} FOR UPDATE""").ToListAsync(ct);

        var readings = db.MeterReadings.AsNoTracking().Where(x => x.UnitId == reading.UnitId);
        var previous = await readings.Where(x => x.ReadOn < reading.ReadOn)
            .OrderByDescending(x => x.ReadOn).FirstOrDefaultAsync(ct);
        var next = await readings.Where(x => x.ReadOn > reading.ReadOn)
            .OrderBy(x => x.ReadOn).FirstOrDefaultAsync(ct);

        if (!reading.FitsBetween(previous, next))
            return false;

        db.MeterReadings.Add(reading);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
