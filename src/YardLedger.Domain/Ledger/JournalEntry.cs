namespace YardLedger.Domain.Ledger;

public sealed class JournalEntry
{
    private readonly List<JournalLine> _lines = [];

    // Used by EF Core when loading saved entries.
    private JournalEntry()
    {
        Description = "";
    }

    private JournalEntry(DateOnly date, string description, JournalLine[] lines)
    {
        Date = date;
        Description = description;
        _lines.AddRange(lines);
    }

    public Guid Id { get; } = Guid.NewGuid();
    public DateOnly Date { get; }
    public string Description { get; }
    public IReadOnlyList<JournalLine> Lines => _lines.AsReadOnly();

    public static JournalEntry Post(DateOnly date, string description, params JournalLine[] lines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (lines.Length < 2)
            throw new ArgumentException("An entry needs at least two lines.", nameof(lines));
        if (lines.Sum(line => line.AmountCents) != 0)
            throw new ArgumentException("Debits must equal credits.", nameof(lines));

        return new JournalEntry(date, description, lines);
    }
}
