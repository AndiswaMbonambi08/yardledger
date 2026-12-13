namespace YardLedger.Domain.Imports;

// A line without a lease is waiting in the review queue.
public sealed class BankLine
{
    public BankLine(string fingerprint, DateOnly date, string description, long amountCents,
        Guid? leaseId, Guid? journalEntryId)
    {
        Fingerprint = fingerprint;
        Date = date;
        Description = description;
        AmountCents = amountCents;
        LeaseId = leaseId;
        JournalEntryId = journalEntryId;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public string Fingerprint { get; }
    public DateOnly Date { get; }
    public string Description { get; }
    public long AmountCents { get; }
    public Guid? LeaseId { get; }
    public Guid? JournalEntryId { get; }
}
