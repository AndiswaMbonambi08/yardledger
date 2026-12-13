using YardLedger.Domain.Electricity;

namespace YardLedger.Tests.Electricity;

public class ElectricityCalculatorTests
{
    // Old: first 50 kWh at 200c, rest at 300c. From 1 July: first 50 kWh at 225c, rest at 340c.
    private static readonly Tariff[] Tariffs =
    [
        new(new DateOnly(2025, 7, 1), 50, 200, 300),
        new(new DateOnly(2026, 7, 1), 50, 225, 340)
    ];

    [Fact]
    public void Period_across_1_July_is_split_equally()
    {
        // 16 June to 16 July: 15 + 15 days, 120 kWh, so 60 kWh and a 25 kWh block each.
        // Old: 25 x 200 + 35 x 300 = 15500
        // New: 25 x 225 + 35 x 340 = 17525
        var result = ElectricityCalculator.Calculate(
            new DateOnly(2026, 6, 16), new DateOnly(2026, 7, 16), 120, Tariffs);

        Assert.Equal(new long[] { 15_500, 17_525 }, result.Select(s => s.AmountCents));
    }

    [Fact]
    public void Unequal_split_rounds_each_part_to_cents()
    {
        // 21 June to 21 July: 10 + 20 days, 90 kWh.
        // Old: 30 kWh, block 16.667: 16.667 x 200 + 13.333 x 300 = 7333.33
        // New: 60 kWh, block 33.333: 33.333 x 225 + 26.667 x 340 = 16566.67
        var result = ElectricityCalculator.Calculate(
            new DateOnly(2026, 6, 21), new DateOnly(2026, 7, 21), 90, Tariffs);

        Assert.Equal(new long[] { 7_333, 16_567 }, result.Select(s => s.AmountCents));
    }

    [Fact]
    public void Period_starting_on_1_July_uses_only_the_new_tariff()
    {
        // 40 kWh is inside the first block: 40 x 225 = 9000
        var result = ElectricityCalculator.Calculate(
            new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 31), 40, Tariffs);

        Assert.Equal(9_000, Assert.Single(result).AmountCents);
    }
}
