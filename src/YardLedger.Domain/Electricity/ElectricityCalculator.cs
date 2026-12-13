namespace YardLedger.Domain.Electricity;

public sealed record TariffSegment(DateOnly From, int Days, decimal Kwh, long AmountCents);

public static class ElectricityCalculator
{
    // "from" is included and "to" is not, so one period's end is the next period's start.
    public static IReadOnlyList<TariffSegment> Calculate(
        DateOnly from, DateOnly to, decimal kwh, IEnumerable<Tariff> tariffs)
    {
        if (to <= from)
            throw new ArgumentException("A reading period needs at least one day.", nameof(to));
        ArgumentOutOfRangeException.ThrowIfNegative(kwh);

        var ordered = tariffs.OrderBy(t => t.EffectiveFrom).ToArray();
        var totalDays = to.DayNumber - from.DayNumber;
        var segments = new List<TariffSegment>();

        for (var start = from; start < to;)
        {
            var tariff = ordered.LastOrDefault(t => t.EffectiveFrom <= start)
                ?? throw new InvalidOperationException($"No tariff applies on {start:yyyy-MM-dd}.");
            var next = ordered.FirstOrDefault(t => t.EffectiveFrom > start);
            var end = next is not null && next.EffectiveFrom < to ? next.EffectiveFrom : to;
            var days = end.DayNumber - start.DayNumber;

            // Usage and the cheap block are both shared by days.
            var used = kwh * days / totalDays;
            var first = Math.Min(used, tariff.FirstBlockKwh * days / totalDays);
            var cents = first * tariff.FirstRateCents + (used - first) * tariff.RestRateCents;

            segments.Add(new TariffSegment(start, days, used,
                (long)Math.Round(cents, MidpointRounding.AwayFromZero)));
            start = end;
        }

        return segments.AsReadOnly();
    }
}
