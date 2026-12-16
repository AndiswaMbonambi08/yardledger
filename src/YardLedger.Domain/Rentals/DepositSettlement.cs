namespace YardLedger.Domain.Rentals;

public sealed record DepositSettlement(
    long DepositHeldCents,
    long TotalDeductionsCents,
    long RefundCents,
    long RemainingDueCents)
{
    public static DepositSettlement Calculate(
        long depositHeldCents, IEnumerable<long> deductions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(depositHeldCents);

        long total = 0;

        foreach (var amount in deductions)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            if (amount > long.MaxValue - total)
                throw new ArgumentException("Total deductions are too large.");

            total += amount;
        }

        return new DepositSettlement(
            depositHeldCents,
            total,
            Math.Max(0, depositHeldCents - total),
            Math.Max(0, total - depositHeldCents));
    }
}
