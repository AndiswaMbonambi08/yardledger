using System.Text.RegularExpressions;
using YardLedger.Domain.Rentals;

namespace YardLedger.Domain.Imports;

public static class ReferenceMatcher
{
    // Returns a lease only when exactly one reference is found. Anything unclear goes to review.
    public static Guid? Match(string description, IEnumerable<Lease> leases)
    {
        var words = Regex.Split(description.ToUpperInvariant(), @"[^\p{L}\p{Nd}]+")
            .Where(word => word.Length > 0)
            .ToArray();

        // Join up to three neighbouring words, so "room 1" matches ROOM1 but "room 10" does not.
        var candidates = new HashSet<string>();
        for (var start = 0; start < words.Length; start++)
            for (var count = 1; count <= 3 && start + count <= words.Length; count++)
                candidates.Add(string.Concat(words.Skip(start).Take(count)));

        var matches = leases.Where(lease => candidates.Contains(lease.PaymentReference)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0].Id : null;
    }
}
