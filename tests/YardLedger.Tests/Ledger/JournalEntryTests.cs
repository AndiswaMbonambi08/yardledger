using YardLedger.Domain.Ledger;

namespace YardLedger.Tests.Ledger;

public class JournalEntryTests
{
    private static readonly DateOnly Date = new(2026, 12, 1);
    private static readonly Guid LeaseId = Guid.NewGuid();

    [Fact]
    public void Balanced_entry_is_accepted()
    {
        var entry = JournalEntry.Post(Date, "December rent",
            new JournalLine(Account.TenantReceivable, 150_000, LeaseId),
            new JournalLine(Account.RentIncome, -150_000));

        Assert.Equal(2, entry.Lines.Count);
    }

    [Fact]
    public void Unbalanced_entry_is_refused()
    {
        Assert.Throws<ArgumentException>(() => JournalEntry.Post(Date, "December rent",
            new JournalLine(Account.TenantReceivable, 150_000, LeaseId),
            new JournalLine(Account.RentIncome, -149_999)));
    }

    [Fact]
    public void Receivable_line_without_a_lease_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new JournalLine(Account.TenantReceivable, 100));
    }
}
