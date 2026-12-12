namespace YardLedger.Domain.Rentals;

public sealed class Lease
{
    public Lease(DateOnly startDate, DateOnly? endDate, long rentCents, long depositCents)
    {
        if (endDate < startDate)
            throw new ArgumentException("A lease cannot end before it starts.", nameof(endDate));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rentCents);
        ArgumentOutOfRangeException.ThrowIfNegative(depositCents);

        StartDate = startDate;
        EndDate = endDate;
        RentCents = rentCents;
        DepositCents = depositCents;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public DateOnly StartDate { get; }
    public DateOnly? EndDate { get; }
    public long RentCents { get; }
    public long DepositCents { get; }

    public bool IsActiveOn(DateOnly date) => date >= StartDate && (EndDate is null || date <= EndDate);
}
