using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Ledger;

namespace YardLedger.Infrastructure.Billing;

public sealed class ArrearsReminderRun(LedgerDbContext db, TimeProvider clock)
{
    public Task<int> RunAsync(CancellationToken ct = default)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        var month = new DateOnly(today.Year, today.Month, 1);

        // Today's payments reduce old debts, but today's new charges
        // are not yet overdue. The database prevents duplicate reminders.
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO arrears_reminders ("LeaseId", "Month", "QueuedOn")
            SELECT l."LeaseId", {month}, {today}
            FROM journal_lines AS l
            JOIN journal_entries AS e ON e."Id" = l."JournalEntryId"
            WHERE l."Account" = {Account.TenantReceivable.ToString()}
              AND l."LeaseId" IS NOT NULL
              AND e."Date" <= {today}
              AND (l."AmountCents" < 0 OR e."Date" < {today})
            GROUP BY l."LeaseId"
            HAVING SUM(l."AmountCents") > 0
            ON CONFLICT ("LeaseId", "Month") DO NOTHING
            """, ct);
    }
}
