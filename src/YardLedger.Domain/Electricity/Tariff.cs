namespace YardLedger.Domain.Electricity;

// Rates are in cents per kWh. The first block is cheaper than the rest.
public sealed class Tariff
{
    public Tariff(DateOnly effectiveFrom, decimal firstBlockKwh, decimal firstRateCents, decimal restRateCents)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(firstBlockKwh);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(firstRateCents);
        ArgumentOutOfRangeException.ThrowIfLessThan(restRateCents, firstRateCents);

        EffectiveFrom = effectiveFrom;
        FirstBlockKwh = firstBlockKwh;
        FirstRateCents = firstRateCents;
        RestRateCents = restRateCents;
    }

    public DateOnly EffectiveFrom { get; }
    public decimal FirstBlockKwh { get; }
    public decimal FirstRateCents { get; }
    public decimal RestRateCents { get; }
}
