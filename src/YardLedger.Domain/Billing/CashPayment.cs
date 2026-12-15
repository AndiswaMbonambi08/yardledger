namespace YardLedger.Domain.Billing;

// The id is the caller's idempotency key, so sending the same request twice records one payment.
public sealed class CashPayment
{
    public CashPayment(Guid id, Guid leaseId, DateOnly date, long amountCents, Guid journalEntryId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountCents);

        Id = id;
        LeaseId = leaseId;
        Date = date;
        AmountCents = amountCents;
        JournalEntryId = journalEntryId;
    }

    public Guid Id { get; }
    public Guid LeaseId { get; }
    public DateOnly Date { get; }
    public long AmountCents { get; }
    public Guid JournalEntryId { get; }
}
