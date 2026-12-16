using YardLedger.Domain.Rentals;

namespace YardLedger.Tests.Rentals;

public class DepositSettlementTests
{
    [Fact]
    public void Itemised_deductions_reduce_the_refund()
    {
        // R1 500 deposit minus R400 outstanding rent
        // and R200 repairs leaves a refund of R900.
        var result = DepositSettlement.Calculate(
            150_000, [40_000, 20_000]);

        Assert.Equal(60_000, result.TotalDeductionsCents);
        Assert.Equal(90_000, result.RefundCents);
        Assert.Equal(0, result.RemainingDueCents);
    }

    [Fact]
    public void Deductions_above_the_deposit_leave_an_amount_due()
    {
        var result = DepositSettlement.Calculate(
            50_000, [60_000, 10_000]);

        Assert.Equal(0, result.RefundCents);
        Assert.Equal(20_000, result.RemainingDueCents);
    }

    [Fact]
    public void No_deductions_returns_the_full_deposit()
    {
        var result = DepositSettlement.Calculate(150_000, []);

        Assert.Equal(150_000, result.RefundCents);
        Assert.Equal(0, result.RemainingDueCents);
    }

    [Fact]
    public void Negative_deductions_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DepositSettlement.Calculate(150_000, [-100]));
    }
}
