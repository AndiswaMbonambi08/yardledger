using Microsoft.EntityFrameworkCore;
using Npgsql;
using YardLedger.Domain.Imports;
using YardLedger.Domain.Ledger;

namespace YardLedger.Infrastructure.Imports;

public sealed record ImportResult(int Matched, int ForReview, int Duplicates, int Ignored);

public sealed class BankImporter(LedgerDbContext db)
{
    public async Task<ImportResult> ImportAsync(string csv, CancellationToken ct = default)
    {
        var rows = BankCsv.Parse(csv);
        var leases = await db.Leases.AsNoTracking().ToListAsync(ct);
        int matched = 0, forReview = 0, duplicates = 0;
        var ignored = rows.Count(row => row.AmountCents <= 0);

        foreach (var (row, fingerprint) in BankFingerprint.For(rows.Where(row => row.AmountCents > 0)))
        {
            if (await db.BankLines.AnyAsync(line => line.Fingerprint == fingerprint, ct))
            {
                duplicates++;
                continue;
            }

            var leaseId = ReferenceMatcher.Match(row.Description, leases);
            JournalEntry? entry = null;
            if (leaseId is not null)
            {
                entry = JournalEntry.Post(row.Date, "Bank payment",
                    new JournalLine(Account.Bank, row.AmountCents),
                    new JournalLine(Account.TenantReceivable, -row.AmountCents, leaseId));
                db.JournalEntries.Add(entry);
            }

            db.BankLines.Add(new BankLine(fingerprint, row.Date, row.Description, row.AmountCents, leaseId, entry?.Id));

            try
            {
                // The line and its journal entry are saved together or not at all.
                await db.SaveChangesAsync(ct);
                if (leaseId is null) forReview++;
                else matched++;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: LedgerDbContext.OneLinePerFingerprint
            })
            {
                duplicates++;
            }

            db.ChangeTracker.Clear();
        }

        return new ImportResult(matched, forReview, duplicates, ignored);
    }
}
