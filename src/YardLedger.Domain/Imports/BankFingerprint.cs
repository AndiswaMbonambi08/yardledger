using System.Security.Cryptography;
using System.Text;

namespace YardLedger.Domain.Imports;

public static class BankFingerprint
{
    // Two identical payments on one day are both real, so each gets its occurrence number.
    public static IEnumerable<(BankRow Row, string Fingerprint)> For(IEnumerable<BankRow> rows)
    {
        var seen = new Dictionary<string, int>();

        foreach (var row in rows)
        {
            var words = row.Description.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var key = $"{row.Date:yyyy-MM-dd}|{row.AmountCents}|{string.Join(' ', words)}";
            var occurrence = seen.GetValueOrDefault(key) + 1;
            seen[key] = occurrence;

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{key}|{occurrence}"));
            yield return (row, Convert.ToHexString(hash));
        }
    }
}
