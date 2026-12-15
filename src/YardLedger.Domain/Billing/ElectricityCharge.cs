namespace YardLedger.Domain.Billing;

public sealed class ElectricityCharge
{
    public ElectricityCharge(Guid leaseId, DateOnly fromDate, DateOnly toDate, decimal kwh,
        long amountCents, Guid journalEntryId)
    {
        if (toDate <= fromDate)
            throw new ArgumentException("A charge needs at least one day.", nameof(toDate));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountCents);

        LeaseId = leaseId;
        FromDate = fromDate;
        ToDate = toDate;
        Kwh = kwh;
        AmountCents = amountCents;
        JournalEntryId = journalEntryId;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid LeaseId { get; }
    public DateOnly FromDate { get; }
    public DateOnly ToDate { get; }
    public decimal Kwh { get; }
    public long AmountCents { get; }
    public Guid JournalEntryId { get; }
}
