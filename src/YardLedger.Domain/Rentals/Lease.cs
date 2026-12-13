namespace YardLedger.Domain.Rentals;

public sealed class Lease
{
    public Lease(Guid unitId, DateOnly startDate, DateOnly? endDate, long rentCents, long depositCents,
        string paymentReference)
    {
        if (endDate < startDate)
            throw new ArgumentException("A lease cannot end before it starts.", nameof(endDate));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rentCents);
        ArgumentOutOfRangeException.ThrowIfNegative(depositCents);
        ArgumentNullException.ThrowIfNull(paymentReference);

        var reference = string.Concat(paymentReference.Where(char.IsLetterOrDigit)).ToUpperInvariant();
        if (reference.Length < 3 || !reference.Any(char.IsDigit))
            throw new ArgumentException("A reference needs 3 or more characters, including a number.", nameof(paymentReference));

        UnitId = unitId;
        StartDate = startDate;
        EndDate = endDate;
        RentCents = rentCents;
        DepositCents = depositCents;
        PaymentReference = reference;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid UnitId { get; }
    public DateOnly StartDate { get; }
    public DateOnly? EndDate { get; }
    public long RentCents { get; }
    public long DepositCents { get; }
    public string PaymentReference { get; }

    public bool IsActiveOn(DateOnly date) => date >= StartDate && (EndDate is null || date <= EndDate);

    public bool Overlaps(Lease other) =>
        StartDate <= (other.EndDate ?? DateOnly.MaxValue) && other.StartDate <= (EndDate ?? DateOnly.MaxValue);
}
