using System.Text;
using YardLedger.Api.Statements;
using YardLedger.Domain.Statements;

namespace YardLedger.Tests.Statements;

public class StatementPdfTests
{
    [Fact]
    public void Pdf_preserves_full_electricity_billing_period()
    {
        const string description =
            "Electricity 2026-06-16 to 2026-07-16";

        var statement = StatementBuilder.Build(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            new[]
            {
                new LedgerRow(
                    Guid.NewGuid(),
                    new DateOnly(2026, 7, 16),
                    description,
                    33025)
            });

        var pdf = StatementPdf.Render(statement, "DEMO");

        var text = Encoding.ASCII.GetString(pdf);

        Assert.StartsWith("%PDF-1.4", text);
        Assert.Equal(2, text.Split(description).Length - 1);
        Assert.Contains("Closing balance: 330.25", text);
    }
}
