namespace YardLedger.Domain.Rentals;

public sealed class Unit
{
    public Unit(Guid propertyId, string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        PropertyId = propertyId;
        Label = label.Trim();
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid PropertyId { get; }
    public string Label { get; }
}
