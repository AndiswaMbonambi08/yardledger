using YardLedger.Domain.Statements;

namespace YardLedger.Tests.Statements;

public class StatementBuilderTests
{
    private static LedgerRow Row(string date, string description, long cents) =>
        new(Guid.NewGuid(), DateOnly.Parse(date), description, cents);

    [Fact]
    public void Payment_goes_to_the_oldest_charge_first()
    {
        // November 150 000 and December 150 000 are charged, then 200 000 is paid.
        // November is paid in full, December has 50 000 paid and 100 000 owing.
        var statement = StatementBuilder.Build(DateOnly.Parse("2026-12-01"), DateOnly.Parse("2026-12-31"),
        [
            Row("2026-11-01", "Rent 2026-11", 150_000),
            Row("2026-12-01", "Rent 2026-12", 150_000),
            Row("2026-12-05", "Bank payment", -200_000)
        ]);

        Assert.Equal(150_000, statement.OpeningBalanceCents);
        Assert.Equal(new long[] { 300_000, 100_000 }, statement.Lines.Select(l => l.BalanceCents));
        Assert.Equal(100_000, statement.ClosingBalanceCents);

        var december = Assert.Single(statement.Charges);
        Assert.Equal(50_000, december.PaidCents);
        Assert.Equal(100_000, december.OutstandingCents);
    }

    [Fact]
    public void Overpayment_shows_as_a_credit()
    {
        var statement = StatementBuilder.Build(DateOnly.Parse("2026-12-01"), DateOnly.Parse("2026-12-31"),
        [
            Row("2026-12-01", "Rent 2026-12", 150_000),
            Row("2026-12-05", "Bank payment", -200_000)
        ]);

        Assert.Equal(-50_000, statement.ClosingBalanceCents);
        Assert.Equal(50_000, statement.CreditCents);
        Assert.Equal(0, Assert.Single(statement.Charges).OutstandingCents);
    }

    [Fact]
    public void End_date_before_start_date_is_refused()
    {
        Assert.Throws<ArgumentException>(() =>
            StatementBuilder.Build(DateOnly.Parse("2026-12-31"), DateOnly.Parse("2026-12-01"), []));
    }
}
