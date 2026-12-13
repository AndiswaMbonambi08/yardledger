using System.Globalization;

namespace YardLedger.Domain.Imports;

public sealed record BankRow(DateOnly Date, string Description, long AmountCents);

// Format: date,description,amount with dates as yyyy-MM-dd and amounts in rands.
public static class BankCsv
{
    public static IReadOnlyList<BankRow> Parse(string csv)
    {
        var lines = csv.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        if (!lines[0].Trim().Equals("date,description,amount", StringComparison.OrdinalIgnoreCase))
            throw new FormatException("The first line must be: date,description,amount");

        var rows = new List<BankRow>();
        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;

            var parts = lines[i].Split(',');
            if (parts.Length < 3
                || !DateOnly.TryParseExact(parts[0].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)
                || !decimal.TryParse(parts[^1].Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var rands)
                || Math.Abs(rands) > 10_000_000m
                || rands * 100 != decimal.Truncate(rands * 100))
                throw new FormatException($"Line {i + 1} is not valid.");

            // A description may contain commas, so it is everything between the date and the amount.
            var description = string.Join(',', parts[1..^1]).Trim().Trim('"');
            if (description.Length > 200)
                throw new FormatException($"Line {i + 1} has a description over 200 characters.");

            rows.Add(new BankRow(date, description, (long)(rands * 100)));
        }

        return rows;
    }
}
