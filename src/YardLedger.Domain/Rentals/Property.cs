namespace YardLedger.Domain.Rentals;

public sealed class Property
{
    public Property(string name, string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        Name = name.Trim();
        Address = address.Trim();
    }

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string Address { get; }
}
