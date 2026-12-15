namespace YardLedger.Domain.Electricity;

// The number shown on the sub-meter on that date. Usage is the difference between two readings.
public sealed class MeterReading
{
    public MeterReading(Guid unitId, DateOnly readOn, decimal kwh)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kwh);

        UnitId = unitId;
        ReadOn = readOn;
        Kwh = kwh;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid UnitId { get; }
    public DateOnly ReadOn { get; }
    public decimal Kwh { get; }

    // A meter only counts up, so a reading must sit between its neighbours.
    public bool FitsBetween(MeterReading? previous, MeterReading? next) =>
        (previous is null || previous.Kwh <= Kwh) && (next is null || Kwh <= next.Kwh);
}
