namespace YardLedger.Domain.Ledger;

// Positive cents are a debit, negative cents are a credit.
public sealed record JournalLine
{
    public JournalLine(Account account, long amountCents, Guid? leaseId = null)
    {
        if (amountCents == 0)
            throw new ArgumentException("A journal line cannot be zero.", nameof(amountCents));
        if (account == Account.TenantReceivable && leaseId is null)
            throw new ArgumentException("A receivable line needs a lease.", nameof(leaseId));

        Account = account;
        AmountCents = amountCents;
        LeaseId = leaseId;
    }

    public Account Account { get; }
    public long AmountCents { get; }
    public Guid? LeaseId { get; }
}
