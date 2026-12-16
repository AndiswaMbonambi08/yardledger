using System.Globalization;
using System.Text;
using YardLedger.Domain.Statements;

namespace YardLedger.Api.Statements;

// A plain one-font PDF, written by hand so no package or font file is needed.
public static class StatementPdf
{
    private const int LinesPerPage = 58;

    public static byte[] Render(Statement statement, string reference)
    {
        var pages = Layout(statement, reference).Chunk(LinesPerPage).ToList();
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{string.Join(' ', pages.Select((_, i) => $"{4 + i * 2} 0 R"))}] /Count {pages.Count} >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>"
        };

        for (var i = 0; i < pages.Count; i++)
        {
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {5 + i * 2} 0 R >>");

            var text = new StringBuilder("BT\n/F1 9 Tf\n12 TL\n40 812 Td\n");
            foreach (var line in pages[i])
                text.Append('(').Append(Escape(line)).Append(") '\n");
            text.Append("ET");

            objects.Add($"<< /Length {text.Length} >>\nstream\n{text}\nendstream");
        }

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var n = 0; n < objects.Count; n++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{n + 1} 0 obj\n{objects[n]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static List<string> Layout(Statement s, string reference)
    {
        var lines = new List<string>
        {
            "YARDLEDGER STATEMENT",
            $"Payment reference: {Clean(reference)}",
            $"Period: {s.From:yyyy-MM-dd} to {s.To:yyyy-MM-dd}",
            "Amounts are in rand. A positive balance is owed to the landlord.",
            "",
            $"Opening balance: {Money(s.OpeningBalanceCents)}",
            "",
            $"{"Date",-12}{"Description",-28}{"Charge",12}{"Payment",12}{"Balance",12}"
        };

        foreach (var line in s.Lines)
            lines.Add($"{line.Date:yyyy-MM-dd}  {Fit(line.Description, 28),-28}{Cell(line.ChargeCents),12}{Cell(line.PaymentCents),12}{Money(line.BalanceCents),12}");

        lines.Add("");
        lines.Add($"Closing balance: {Money(s.ClosingBalanceCents)}");
        lines.Add("");
        lines.Add("What each charge has been paid by (oldest charge first)");
        lines.Add($"{"Date",-12}{"Description",-28}{"Amount",12}{"Paid",12}{"Owing",12}");

        foreach (var charge in s.Charges)
            lines.Add($"{charge.Date:yyyy-MM-dd}  {Fit(charge.Description, 28),-28}{Money(charge.AmountCents),12}{Money(charge.PaidCents),12}{Money(charge.OutstandingCents),12}");

        if (s.CreditCents > 0)
            lines.Add($"Credit from overpayment: {Money(s.CreditCents)}");

        return lines;
    }

    private static string Money(long cents) => (cents / 100m).ToString("N2", CultureInfo.InvariantCulture);

    private static string Cell(long cents) => cents == 0 ? "" : Money(cents);

    private static string Fit(string text, int width)
    {
        var clean = Clean(text);
        return clean.Length <= width - 1 ? clean : clean[..(width - 1)];
    }

    // Keeps the file plain ASCII, so a character count equals a byte count.
    private static string Clean(string text) =>
        new(text.Select(c => c is >= ' ' and <= '~' ? c : '?').ToArray());

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
