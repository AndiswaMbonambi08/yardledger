using YardLedger.Domain.Ledger;

namespace YardLedger.Tests.Ledger;

public class PaymentAllocatorTests
{
    private static readonly OpenCharge November = new(Guid.NewGuid(), new DateOnly(2026, 11, 1), 150_000);
    private static readonly OpenCharge December = new(Guid.NewGuid(), new DateOnly(2026, 12, 1), 150_000);

    [Fact]
    public void Oldest_charge_is_paid_first()
    {
        var result = PaymentAllocator.Allocate(200_000, [December, November]);

        Assert.Equal(
            new[] { new Allocation(November.Id, 150_000), new Allocation(December.Id, 50_000) },
            result.Allocations);
        Assert.Equal(0, result.UnallocatedCents);
    }

    [Fact]
    public void Overpayment_is_left_unallocated()
    {
        var result = PaymentAllocator.Allocate(400_000, [November, December]);

        Assert.Equal(100_000, result.UnallocatedCents);
    }

    [Fact]
    public void Zero_payment_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PaymentAllocator.Allocate(0, [November]));
    }
}
