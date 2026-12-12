namespace YardLedger.Domain.Billing;

public sealed class BillingCharge
{
    public BillingCharge(Guid leaseId, DateOnly month, long amountCents, Guid journalEntryId)
    {
        if (month.Day != 1)
            throw new ArgumentException("A billing month is its first day.", nameof(month));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountCents);

        LeaseId = leaseId;
        Month = month;
        AmountCents = amountCents;
        JournalEntryId = journalEntryId;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid LeaseId { get; }
    public DateOnly Month { get; }
    public long AmountCents { get; }
    public Guid JournalEntryId { get; }
}
