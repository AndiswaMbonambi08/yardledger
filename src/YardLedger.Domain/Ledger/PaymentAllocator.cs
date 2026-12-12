namespace YardLedger.Domain.Ledger;

public sealed record OpenCharge(Guid Id, DateOnly DueDate, long OutstandingCents);

public sealed record Allocation(Guid ChargeId, long AmountCents);

public sealed record AllocationResult(IReadOnlyList<Allocation> Allocations, long UnallocatedCents);

public static class PaymentAllocator
{
    // The charges passed in must all belong to the lease that paid.
    public static AllocationResult Allocate(long paymentCents, IEnumerable<OpenCharge> charges)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(paymentCents);

        var allocations = new List<Allocation>();
        var remaining = paymentCents;

        foreach (var charge in charges.OrderBy(c => c.DueDate).ThenBy(c => c.Id))
        {
            if (remaining == 0)
                break;
            if (charge.OutstandingCents <= 0)
                continue;

            var amount = Math.Min(remaining, charge.OutstandingCents);
            allocations.Add(new Allocation(charge.Id, amount));
            remaining -= amount;
        }

        return new AllocationResult(allocations.AsReadOnly(), remaining);
    }
}
